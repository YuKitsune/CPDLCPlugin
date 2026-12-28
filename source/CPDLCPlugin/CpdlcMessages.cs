namespace CPDLCPlugin;

/// <summary>
/// The messages that other plugins (for example, the buttons of the Eurocat Menus plugin) use to control the CPDLC
/// plugin. Send these messages to the mailbox <see cref="Extension.MailboxName"/>. The plugin ignores the payload,
/// unless the description of the message gives a payload.
/// </summary>
public static class CpdlcMessages
{
    /// <summary>
    /// Opens or closes the CPDLC Setup window.
    /// </summary>
    public const string ToggleSetupWindow = "dev.eoinmotherway.cpdlc.toggle-setup-window";

    /// <summary>
    /// Opens or closes the ADS Contract window for the selected track.
    /// </summary>
    public const string ToggleAdsContractWindow = "dev.eoinmotherway.cpdlc.toggle-ads-contract-window";

    /// <summary>
    /// Opens or closes the CPDLC History window for the selected track.
    /// </summary>
    public const string ToggleHistoryWindow = "dev.eoinmotherway.cpdlc.toggle-history-window";

    /// <summary>
    /// A request for the next data authority of an aircraft (for example, from the CMC function of the Eurocat Flight
    /// Plan Window). The payload is a JSON object with the property <c>Callsign</c>. The reply is a JSON object with the
    /// property <c>NextDataAuthority</c>: the ATSU code, or <c>null</c> if this station is not the current data
    /// authority of the aircraft, or the aircraft has no next data authority.
    /// </summary>
    public const string GetNextDataAuthority = "dev.eoinmotherway.cpdlc.get-next-data-authority";

    /// <summary>
    /// A request to change the next data authority of an aircraft by hand. The payload is a JSON object with the
    /// properties <c>Callsign</c> and <c>NextDataAuthority</c> (the ATSU code). An empty or <c>null</c>
    /// <c>NextDataAuthority</c> clears the change, and the plugin calculates the next data authority again. The reply is
    /// a JSON object with the properties <c>NextDataAuthority</c> (the new next data authority, or <c>null</c>) and
    /// <c>Error</c> (<c>null</c>, or the reason that the plugin did not change it).
    /// </summary>
    public const string ChangeNextDataAuthority = "dev.eoinmotherway.cpdlc.change-next-data-authority";

    /// <summary>
    /// A request to instruct an aircraft to log on (CM logon) to a station. The payload is a JSON object with the
    /// properties <c>Callsign</c> and <c>StationId</c> (the ATSU code). The reply is a JSON object with the property
    /// <c>Error</c>: <c>null</c>, or the reason that the plugin did not send the instruction.
    /// </summary>
    public const string InstructLogon = "dev.eoinmotherway.cpdlc.instruct-logon";

    // The plugin sends these messages to all plugins when a window opens or closes. The payload is an empty JSON object.

    public const string SetupWindowOpened = "dev.eoinmotherway.cpdlc.setup-window-opened";
    public const string SetupWindowClosed = "dev.eoinmotherway.cpdlc.setup-window-closed";
    public const string AdsContractWindowOpened = "dev.eoinmotherway.cpdlc.ads-contract-window-opened";
    public const string AdsContractWindowClosed = "dev.eoinmotherway.cpdlc.ads-contract-window-closed";
    public const string HistoryWindowOpened = "dev.eoinmotherway.cpdlc.history-window-opened";
    public const string HistoryWindowClosed = "dev.eoinmotherway.cpdlc.history-window-closed";
}
