namespace CPDLCPlugin;

public interface INextDataAuthorityInfo
{
}

public sealed class NoneNextDataAuthorityInfo : INextDataAuthorityInfo
{
    public static readonly NoneNextDataAuthorityInfo Instance = new();
    private NoneNextDataAuthorityInfo() { }
}

public sealed record ErrorNextDataAuthorityInfo(string ErrorMessage) : INextDataAuthorityInfo;

public sealed record ValidNextDataAuthorityInfo(
    string NextDataAuthority,
    DateTimeOffset ExitTime) : INextDataAuthorityInfo;

/// <summary>
/// A next data authority that another plugin set (for example, the CMC function of the Eurocat Flight Plan Window).
/// The plugin does not calculate the next data authority of the aircraft again until another plugin clears it.
/// </summary>
/// <param name="ExitTime">The exit time of the calculated next data authority, if there was one.</param>
public sealed record ManualNextDataAuthorityInfo(
    string NextDataAuthority,
    DateTimeOffset? ExitTime) : INextDataAuthorityInfo;
