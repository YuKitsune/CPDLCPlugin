using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;
using CPDLCServer.AcarsConnections.Traffic;
using CPDLC.Messages;
using CPDLCServer.AdscContracts;
using CPDLCServer.AdscContracts.MessageLog;
using CPDLCServer.AdscContracts.Reports;
using CPDLCServer.Cpdlc;
using CPDLCServer.Cpdlc.Dialogues;
using CPDLCServer.Cpdlc.Downlinks;
using CPDLCServer.Cpdlc.Uplinks;
using CPDLCServer.Infrastructure;
using CPDLCServer.Logging;

namespace CPDLCServer.AcarsConnections.Hoppie;

public class HoppieAcarsConnection : IAcarsConnection
{
    // The server is only for VATSIM
    const string FlightSimulationNetwork = "VATSIM";

    static readonly TimeSpan SlowParseThreshold = TimeSpan.FromSeconds(1);

    readonly HoppiesConfiguration _configuration;
    readonly HttpClient _httpClient;
    readonly IClock _clock;
    readonly IMessageIdProvider _messageIdProvider;
    readonly IAdscMessageLogRepository _adscMessageLogRepository;
    readonly AcarsTrafficLog _trafficLog;
    readonly ILogger _logger;

    // One channel for all received messages, so that they are processed in the order that they arrived
    readonly Channel<ReceivedAcarsMessage> _messageChannel = Channel.CreateUnbounded<ReceivedAcarsMessage>();

    // The message ID of the last logon request from each aircraft. The reply to the logon request refers to it.
    readonly ConcurrentDictionary<string, int> _logonRequestMessageIds = new();

    // The message ID of the END SERVICE uplink to each aircraft that gets a LOGOFF after the response
    readonly ConcurrentDictionary<string, int> _queuedLogoffs = new();
    readonly Random _random = Random.Shared;

    CancellationTokenSource? _pollCancellationTokenSource;
    Task? _pollTask;
    DateTimeOffset? _lastSendTime;

    bool _disposed;

    public ChannelReader<ReceivedAcarsMessage> MessageReader => _messageChannel.Reader;
    public string StationId => _configuration.StationIdentifier;

    public HoppieAcarsConnection(
        HoppiesConfiguration configuration,
        HttpClient httpClient,
        IClock clock,
        IMessageIdProvider messageIdProvider,
        IAdscMessageLogRepository adscMessageLogRepository,
        AcarsTrafficLog trafficLog,
        ILogger logger)
    {
        _configuration = configuration;
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(15);
        _clock = clock;
        _messageIdProvider = messageIdProvider;
        _adscMessageLogRepository = adscMessageLogRepository;
        _trafficLog = trafficLog;
        _logger = logger
            .ForContext(LogArea.PropertyName, LogArea.Acars)
            .ForContext(LogArea.AcarsConnectionIdPropertyName, _configuration.AcarsConnectionId);
    }

    public Task Connect(CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        _pollCancellationTokenSource = new CancellationTokenSource();
        _pollTask = Poll(_pollCancellationTokenSource.Token);

        _logger.Information("Connected to Hoppies ACARS network");

        return Task.CompletedTask;
    }

    public async Task Send(UplinkMessage message, CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        // Hoppie has no END SERVICE. The aircraft ends the connection when it receives LOGOFF.
        // If the END SERVICE is with other elements that need a response, remove it, and send the LOGOFF after the
        // response, so that the pilot can respond to the other elements. If not, the END SERVICE element is LOGOFF.
        var logoffIsQueued = ControlMessages.NeedsLogoffAfterResponse(message);
        if (logoffIsQueued)
            _queuedLogoffs[message.Recipient] = message.MessageId;

        try
        {
            var packet = SerializeCpdlcMessage(message, logoffIsQueued);
            await SendPacket(message.Recipient, "cpdlc", packet, cancellationToken);
        }
        catch
        {
            _queuedLogoffs.TryRemove(message.Recipient, out _);
            throw;
        }
    }

    public async Task SendConnectionRequest(string callsign, int messageId, CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        await SendPacket(callsign, "cpdlc", $"/data2/{messageId}//NE/CONNECTION REQUESTED @{StationId}@", cancellationToken);
    }

    public async Task AcceptLogon(string callsign, int messageId, CancellationToken cancellationToken)
    {
        await SendLogonReply(callsign, messageId, "LOGON ACCEPTED", cancellationToken);
    }

    public async Task RejectLogon(string callsign, int messageId, CancellationToken cancellationToken)
    {
        await SendLogonReply(callsign, messageId, "LOGON REJECTED. NO ATS AVBL.", cancellationToken);
    }

    async Task SendLogonReply(string callsign, int messageId, string text, CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        var replyToId = _logonRequestMessageIds.TryRemove(callsign, out var logonRequestMessageId)
            ? logonRequestMessageId.ToString()
            : string.Empty;

        await SendPacket(callsign, "cpdlc", $"/data2/{messageId}/{replyToId}/NE/{text}", cancellationToken);
    }

    // Sends the queued LOGOFF when the aircraft responds to the END SERVICE uplink. A negative response keeps the
    // connection, so the logoff is removed and not sent.
    async Task SendQueuedLogoff(ReceivedDownlink downlink, CancellationToken cancellationToken)
    {
        if (!_queuedLogoffs.TryGetValue(downlink.Sender, out var endServiceMessageId) ||
            downlink.MessageReference != endServiceMessageId)
            return;

        var elementIds = downlink.Elements.Select(e => e.Id).ToArray();
        var isPositive = elementIds.Any(id => id is DownlinkElementIds.Wilco or DownlinkElementIds.Roger or DownlinkElementIds.Affirm);
        var isNegative = elementIds.Any(id => id is DownlinkElementIds.Unable or DownlinkElementIds.Negative);

        // For example, STANDBY. The aircraft responds again later.
        if (!isPositive && !isNegative)
            return;

        if (!_queuedLogoffs.TryRemove(downlink.Sender, out _))
            return;

        if (isNegative)
        {
            _logger.Information("{Callsign} did not accept END SERVICE {MessageId}, so the connection stays open", downlink.Sender, endServiceMessageId);
            return;
        }

        _logger.Information("Sending LOGOFF to {Callsign} after the response to END SERVICE {MessageId}", downlink.Sender, endServiceMessageId);

        // A failure must not stop the other received messages
        try
        {
            var logoffMessageId = await _messageIdProvider.GetNextMessageId(
                _configuration.AcarsConnectionId,
                downlink.Sender,
                cancellationToken);

            await SendPacket(
                downlink.Sender,
                "cpdlc",
                $"/data2/{logoffMessageId}//NE/LOGOFF",
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.Error(ex, "Failed to send LOGOFF to {Callsign}", downlink.Sender);
        }
    }

    public async Task RequestPeriodicAdscContract(string callsign, TimeSpan reportingInterval, CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        var reportingIntervalSeconds = (int)reportingInterval.TotalSeconds;
        if (reportingIntervalSeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(reportingInterval), reportingInterval, "Reporting interval must be one second or more");

        await SendAdscPacket(callsign, $"REQUEST PERIODIC {reportingIntervalSeconds}", cancellationToken);
    }

    // Hoppie has no separate demand contract. A periodic request with an interval of zero asks for one report.
    public async Task RequestAdscDemandReport(string callsign, CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        await SendAdscPacket(callsign, "REQUEST PERIODIC 0", cancellationToken);
    }

    public async Task CancelAdscContract(string callsign, CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        await SendAdscPacket(callsign, "REQUEST CANCEL", cancellationToken);
    }

    async Task SendAdscPacket(string callsign, string packet, CancellationToken cancellationToken)
    {
        await SendPacket(callsign, "ads-c", packet, cancellationToken);
        await LogAdscPacket(callsign, AdscMessageDirection.Uplink, packet, cancellationToken);
    }

    async Task LogAdscPacket(string callsign, AdscMessageDirection direction, string packet, CancellationToken cancellationToken)
    {
        var entry = new AdscMessageLogEntry(
            _clock.UtcNow(),
            _configuration.AcarsConnectionId,
            _configuration.StationIdentifier,
            callsign,
            direction,
            packet);
        await _adscMessageLogRepository.Add(entry, cancellationToken);
    }

    async Task SendPacket(string to, string messageType, string packet, CancellationToken cancellationToken)
    {
        var parameters = new Dictionary<string, string>
        {
            ["logon"] = _configuration.AuthenticationCode,
            ["network"] = FlightSimulationNetwork,
            ["from"] = _configuration.StationIdentifier,
            ["to"] = to,
            ["type"] = messageType
        };

        if (!string.IsNullOrEmpty(packet))
            parameters["packet"] = packet;

        try
        {
            _logger.Verbose("Sending {MessageType} to {Recipient} with packet {Packet}", messageType, to, packet);
            var responseText = await Post(parameters, cancellationToken);
            _logger.Verbose("Send response: {Response}", responseText);

            _lastSendTime = _clock.UtcNow();
        }
        catch (HttpRequestException ex)
        {
            _logger.Error(ex, "Failed to send message");
            throw;
        }
        catch (TaskCanceledException ex) when (ex.CancellationToken != cancellationToken)
        {
            _logger.Warning("Send request timed out, skipping");
        }
    }

    // Sends a request to the ACARS network, and keeps the request and the response in the traffic log
    async Task<string> Post(Dictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        var time = _clock.UtcNow();
        var stopwatch = Stopwatch.StartNew();
        int? statusCode = null;
        string? responseText = null;
        string? error = null;

        try
        {
            var content = new FormUrlEncodedContent(parameters);
            var response = await _httpClient.PostAsync(_configuration.Url, content, cancellationToken);
            statusCode = (int)response.StatusCode;
            responseText = await response.Content.ReadAsStringAsync(cancellationToken);

            response.EnsureSuccessStatusCode();
            return responseText;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            throw;
        }
        finally
        {
            _trafficLog.Add(
                _configuration.AcarsConnectionId,
                new AcarsTrafficEntry(
                    time,
                    parameters["type"],
                    AcarsTrafficLog.FormatRequest(parameters),
                    statusCode,
                    responseText,
                    stopwatch.Elapsed,
                    error));
        }
    }

    public async Task<string[]> ListConnections(CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        var parameters = new Dictionary<string, string>
        {
            ["logon"] = _configuration.AuthenticationCode,
            ["from"] = _configuration.StationIdentifier,
            ["to"] = "SERVER",
            ["type"] = "ping",
            ["packet"] = "ALL-CALLSIGNS"
        };

        try
        {
            _logger.Verbose("Listing connections");
            var responseText = await Post(parameters, cancellationToken);
            _logger.Verbose("ListConnections response: {Response}", responseText);

            // Parse the response to extract callsigns
            if (string.IsNullOrWhiteSpace(responseText))
                return Array.Empty<string>();

            // Strip "ok" prefix if present
            if (responseText.StartsWith("ok", StringComparison.OrdinalIgnoreCase))
            {
                responseText = responseText[2..].TrimStart();
            }

            if (string.IsNullOrWhiteSpace(responseText))
                return Array.Empty<string>();

            // Strip curly braces if present
            if (responseText.StartsWith('{') && responseText.EndsWith('}'))
            {
                responseText = responseText[1..^1].Trim();
            }

            if (string.IsNullOrWhiteSpace(responseText))
                return Array.Empty<string>();

            // The response contains space-separated callsigns
            var callsigns = responseText
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToArray();

            _logger.Information("Found {Count} active connections", callsigns.Length);
            return callsigns;
        }
        catch (HttpRequestException ex)
        {
            _logger.Error(ex, "Failed to list connections");
            throw;
        }
        catch (TaskCanceledException ex) when (ex.CancellationToken != cancellationToken)
        {
            _logger.Warning("ListConnections request timed out");
            return Array.Empty<string>();
        }
    }

    public async Task Disconnect(CancellationToken cancellationToken)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(HoppieAcarsConnection));

        if (_pollCancellationTokenSource is not null)
            await _pollCancellationTokenSource.CancelAsync();

        if (_pollTask is not null)
            await _pollTask;

        _logger.Information("Disconnected from Hoppies ACARS network");
    }

    async Task Poll(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    _logger.Verbose("Polling for messages");

                    var parameters = new Dictionary<string, string>
                    {
                        ["logon"] = _configuration.AuthenticationCode,
                        ["from"] = _configuration.StationIdentifier,
                        ["to"] = "SERVER",
                        ["type"] = "poll"
                    };

                    var responseText = await Post(parameters, cancellationToken);

                    _logger.Verbose("Poll response: {Response}", responseText);

                    if (!string.IsNullOrWhiteSpace(responseText) && responseText != "ok")
                    {
                        await ParseAndPublishDownlinkMessages(responseText, cancellationToken);
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.Error(ex, "Poll request failed");
                }
                catch (TaskCanceledException ex) when (ex.CancellationToken != cancellationToken)
                {
                    _logger.Warning("Poll request timed out, skipping this attempt");
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Unhandled exception when polling messages");
                }

                var pollInterval = GetPollInterval();
                _logger.Verbose("Poll completed, waiting {PollInterval}", pollInterval);
                await Task.Delay(pollInterval, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.Information("Stopping poll task");
        }
        catch (Exception ex)
        {
            _logger.Fatal(ex, "Unhandled exception when polling messages");
        }
    }

    async Task ParseAndPublishDownlinkMessages(string responseText, CancellationToken cancellationToken)
    {
        if (responseText.StartsWith("ok", StringComparison.OrdinalIgnoreCase))
        {
            responseText = responseText[2..].TrimStart();
        }

        if (string.IsNullOrWhiteSpace(responseText))
            return;

        if (responseText.StartsWith("error", StringComparison.OrdinalIgnoreCase))
        {
            _logger.Warning("Hoppie server error: {Error}", responseText);
            return;
        }

        var messages = ExtractMessages(responseText);

        _logger.Verbose("Extracted {Count} messages", messages.Count);

        // Hoppie deletes the messages when they are polled. A message that cannot be parsed must not stop the other
        // messages, because they cannot be polled again.
        foreach (var messageText in messages)
        {
            try
            {
                await ParseAndPublishMessage(messageText, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.Error(ex, "Failed to parse the message {Message}", messageText);
            }
        }
    }

    async Task ParseAndPublishMessage(string messageText, CancellationToken cancellationToken)
    {
        _logger.Verbose("Extracted: {Message}", messageText);
        var (from, type, packet) = ParseMessage(messageText);

        switch (type.ToLowerInvariant())
        {
            case "cpdlc":
                var controlMessage = ParseControlMessage(from, packet);
                if (controlMessage is not null)
                {
                    _logger.Information("Received {ControlMessage} from {From}", controlMessage.GetType().Name, from);
                    _messageChannel.Writer.TryWrite(controlMessage);
                    break;
                }

                var downlink = ParseCpdlcDownlink(from, packet);
                _logger.Information("Received {MessageType} from {From}", type, from);
                _messageChannel.Writer.TryWrite(downlink);

                await SendQueuedLogoff(downlink, cancellationToken);
                break;

            case "ads-c":
                // Log the packet before it is parsed, so that packets that cannot be parsed are also in the log
                await LogAdscPacket(from, AdscMessageDirection.Downlink, packet, cancellationToken);

                var adscMessage = ParseAdscDownlink(from, packet);
                if (adscMessage is null)
                    break;

                _logger.Information("Received {MessageType} from {From}", type, from);
                _messageChannel.Writer.TryWrite(adscMessage);
                break;

            default:
                _logger.Information("Unsupported message type: {Type}", type);
                break;
        }
    }

    static List<string> ExtractMessages(string responseText)
    {
        var messages = new List<string>();
        var depth = 0;
        var currentMessage = new System.Text.StringBuilder();

        for (var i = 0; i < responseText.Length; i++)
        {
            var c = responseText[i];

            if (c == '{')
            {
                depth++;
                if (depth == 1)
                    continue;
            }
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                {
                    messages.Add(currentMessage.ToString());
                    currentMessage.Clear();
                    continue;
                }
            }

            if (depth > 0)
            {
                currentMessage.Append(c);
            }
        }

        return messages;
    }

    static (string from, string type, string packet) ParseMessage(string messageText)
    {
        var firstBraceIndex = messageText.IndexOf('{');
        if (firstBraceIndex == -1)
        {
            var parts = messageText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
                throw new Exception($"Invalid message format: {messageText}");

            return (parts[0], parts[1], parts.Length > 2 ? string.Join(" ", parts[2..]) : string.Empty);
        }

        var headerParts = messageText[..firstBraceIndex].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (headerParts.Length < 2)
            throw new Exception($"Invalid message format: {messageText}");

        var packet = messageText[(firstBraceIndex + 1)..];
        if (packet.EndsWith('}'))
            packet = packet[..^1];

        return (headerParts[0], headerParts[1], packet);
    }

    // Logon requests and logoffs are Hoppie messages, and not CPDLC elements, so they do not leave the connection
    ReceivedControlMessage? ParseControlMessage(string from, string packet)
    {
        if (packet.StartsWith("/DATA1/", StringComparison.OrdinalIgnoreCase))
            return null;

        var (messageId, _, _, text) = SplitCpdlcPacket(packet);

        if (text.Contains("REQUEST LOGON") || text.Contains("REQUEST LOG ON"))
        {
            _logonRequestMessageIds[from] = messageId;

            // The message IDs start again with a new connection, so a queued logoff of the old connection must not match
            _queuedLogoffs.TryRemove(from, out _);
            return new ReceivedLogonRequest(from, _clock.UtcNow());
        }

        // Only the full text is a logoff, so that a free text message with the word LOGOFF does not end the connection
        if (IsLogoff(text))
        {
            _queuedLogoffs.TryRemove(from, out _);
            return new ReceivedLogoff(from, _clock.UtcNow());
        }

        return null;
    }

    static bool IsLogoff(string text)
    {
        var trimmedText = text.Trim();
        return trimmedText.Equals("LOGOFF", StringComparison.OrdinalIgnoreCase) ||
               trimmedText.Equals("LOG OFF", StringComparison.OrdinalIgnoreCase);
    }

    ReceivedDownlink ParseCpdlcDownlink(string from, string packet)
    {
        if (packet.StartsWith("/DATA1/", StringComparison.OrdinalIgnoreCase))
            return ParseData1Downlink(from, packet);

        var (messageId, replyToId, responseType, text) = SplitCpdlcPacket(packet);

        return new ReceivedDownlink(
            messageId,
            replyToId,
            from,
            responseType,
            ParseElements(from, text),
            _clock.UtcNow());
    }

    // The parser can be slow with long text, so log a warning when it is slow
    IReadOnlyList<DownlinkMessageElement> ParseElements(string from, string text)
    {
        var stopwatch = Stopwatch.StartNew();
        var elements = HoppieDownlinkParser.Parse(text);
        stopwatch.Stop();

        if (stopwatch.Elapsed > SlowParseThreshold)
        {
            _logger.Warning(
                "Parsing the downlink from {From} took {ElapsedMilliseconds} ms: {Text}",
                from,
                stopwatch.ElapsedMilliseconds,
                text);
        }

        return elements;
    }

    // Packet format: /data2/<message ID>/<reply to ID>/<response type>/<text>
    static (int MessageId, int? ReplyToId, CpdlcDownlinkResponseType ResponseType, string Text) SplitCpdlcPacket(string packet)
    {
        var parts = packet.Split('/', 6);
        if (parts.Length != 6)
            throw new MessageParseException($"Invalid CPDLC packet: Expected 6 components, got {parts.Length}: \"{packet}\"");

        var messageId = !string.IsNullOrEmpty(parts[2]) ? int.Parse(parts[2]) : -1;
        int? replyToId = !string.IsNullOrEmpty(parts[3]) ? int.Parse(parts[3]) : null;
        var responseType = parts[4] switch
        {
            "N" => CpdlcDownlinkResponseType.NoResponse,
            "Y" => CpdlcDownlinkResponseType.ResponseRequired,
            _ => throw new NotSupportedException($"Unsupported CPDLC downlink response type: {parts[4]}")
        };

        return (messageId, replyToId, responseType, parts[5]);
    }

    // Some aircraft (for example, PMDG) send position reports in this format:
    //   /DATA1/*/*/*/*/FL380/*/0.84/
    //
    //   OVER MEPAB AT 0501Z, FL380,
    //   ESTIMATING ISTEM AT 0533Z,
    //   ...
    // The first line is a header. The lines after the header contain the text of the report.
    // The report is not a FANS 1/A element, so it is kept as free text.
    ReceivedDownlink ParseData1Downlink(string from, string packet)
    {
        var lines = packet.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var text = lines.Length > 1
            ? string.Join(" ", lines[1..])
            : packet;

        return new ReceivedDownlink(
            -1,
            null,
            from,
            CpdlcDownlinkResponseType.NoResponse,
            [new DownlinkMessageElement(DownlinkElementIds.FreeText, [text])],
            _clock.UtcNow());
    }

    // Packet formats:
    //   REPORT <callsign> <ddHHmm> <latitude> <longitude> <altitude> [<optional groups>]
    //   REJECT
    ReceivedAdscMessage? ParseAdscDownlink(string from, string packet)
    {
        var parts = packet.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            throw new MessageParseException("Invalid ADS-C packet: Packet is empty");

        switch (parts[0])
        {
            case "REJECT":
                return new ReceivedAdscRejection(from, _clock.UtcNow());

            case "REPORT":
                if (parts.Length < 6)
                    throw new MessageParseException($"Invalid ADS-C report: Expected 6 or more components, got {parts.Length}: \"{packet}\"");

                if (!TryParseCoordinate(parts[3], 'N', 'S', 90, out var latitude) ||
                    !TryParseCoordinate(parts[4], 'E', 'W', 180, out var longitude))
                {
                    _logger.Warning("Ignoring ADS-C report from {From}: Cannot read the position: \"{Packet}\"", from, packet);
                    return null;
                }

                // Aircraft do not agree on the format of the optional groups, so ignore them
                var report = new AdscReport(
                    ParseAdscTimestamp(parts[2]),
                    latitude,
                    longitude,
                    ParseAdscAltitude(parts[5]),
                    AdscReportSource.Hoppie);

                return new ReceivedAdscReport(from, report, _clock.UtcNow());

            default:
                throw new MessageParseException($"Unsupported ADS-C packet: \"{packet}\"");
        }
    }

    // Aircraft send coordinates in different formats.
    // For example, a latitude can be "-33.9461", "S33.9461", or "33.9461S".
    static bool TryParseCoordinate(string text, char positiveHemisphere, char negativeHemisphere, double maximum, out double coordinate)
    {
        coordinate = 0;

        var number = text.ToUpperInvariant();
        var sign = 1;
        if (number.Length > 1 && (number[0] == positiveHemisphere || number[0] == negativeHemisphere))
        {
            sign = number[0] == negativeHemisphere ? -1 : 1;
            number = number[1..];
        }
        else if (number.Length > 1 && (number[^1] == positiveHemisphere || number[^1] == negativeHemisphere))
        {
            sign = number[^1] == negativeHemisphere ? -1 : 1;
            number = number[..^1];
        }

        if (!double.TryParse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            return false;

        coordinate = sign * value;
        return Math.Abs(coordinate) <= maximum;
    }

    // Some aircraft send the altitude in feet, and some send it in hundreds of feet.
    // Below 10,000, the altitude is in hundreds of feet.
    static int ParseAdscAltitude(string text)
    {
        var altitude = int.Parse(text, CultureInfo.InvariantCulture);
        return altitude < 10_000 ? altitude * 100 : altitude;
    }

    // The report time has the day of the month, the hour, and the minute (ddHHmm) in UTC.
    // Use the current month, or the previous month if the day is in the future.
    DateTimeOffset ParseAdscTimestamp(string text)
    {
        if (text.Length != 6)
            throw new MessageParseException($"Invalid ADS-C report time: \"{text}\"");

        var day = int.Parse(text[..2], CultureInfo.InvariantCulture);
        var hour = int.Parse(text[2..4], CultureInfo.InvariantCulture);
        var minute = int.Parse(text[4..], CultureInfo.InvariantCulture);

        var now = _clock.UtcNow();
        var month = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        if (day > now.Day)
            month = month.AddMonths(-1);

        return month.AddDays(day - 1).AddHours(hour).AddMinutes(minute);
    }

    TimeSpan GetPollInterval()
    {
        if (_lastSendTime.HasValue)
        {
            var timeSinceLastSend = _clock.UtcNow() - _lastSendTime.Value;
            if (timeSinceLastSend < TimeSpan.FromMinutes(1))
            {
                return TimeSpan.FromSeconds(20);
            }
        }

        return TimeSpan.FromSeconds(_random.Next(45, 76));
    }

    // If a logoff is queued, the END SERVICE element is not in the text. If not, the END SERVICE element is LOGOFF.
    string SerializeCpdlcMessage(UplinkMessage uplinkMessage, bool logoffIsQueued)
    {
        var responseType = uplinkMessage.ResponseType switch
        {
            CpdlcUplinkResponseType.NoResponse => "NE",
            CpdlcUplinkResponseType.WilcoUnable => "WU",
            CpdlcUplinkResponseType.AffirmativeNegative => "AN",
            CpdlcUplinkResponseType.Roger => "R",
            _ => throw new ArgumentException($"Unexpected CpdlcResponseType: {uplinkMessage.ResponseType}")
        };

        var replyToId = uplinkMessage.MessageReference is not null
            ? uplinkMessage.MessageReference.ToString()
            : string.Empty;

        var elements = logoffIsQueued
            ? uplinkMessage.Elements.Where(e => e.Id != UplinkElementIds.EndService).ToArray()
            : uplinkMessage.Elements;

        var text = HoppieUplinkFormatter.Format(elements);

        return $"/data2/{uplinkMessage.MessageId}/{replyToId}/{responseType}/{text}";
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        await Disconnect(CancellationToken.None);

        if (_pollTask is not null)
            _pollTask.Dispose();

        if (_pollCancellationTokenSource is not null)
            _pollCancellationTokenSource.Dispose();

        _httpClient.Dispose();

        _disposed = true;
    }
}
