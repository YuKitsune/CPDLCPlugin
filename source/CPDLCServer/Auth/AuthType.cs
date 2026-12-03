namespace CPDLCServer.Auth;

public enum AuthType
{
    // Administrators log in with their CID and a password. Only administrators can open the pages.
    // The plugin gets a token for the CID that the controller enters.
    BuiltIn,

    // All users log in with VATSIM Connect
    Vatsim
}
