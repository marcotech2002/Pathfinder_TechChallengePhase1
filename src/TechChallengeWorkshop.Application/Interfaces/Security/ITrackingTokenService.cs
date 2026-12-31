namespace TechChallengeWorkshop.Application.Interfaces.Security;

// Tracking tokens let a customer check one service order without signing in.
// Only the hash is stored, so the token works like a password the customer keeps
public interface ITrackingTokenService
{
    // A new random token and its hash. The token is handed to the customer once; only the hash is saved
    TrackingToken Generate();

    // The hash to look up a token the customer presented. Any text is accepted:
    // a malformed token simply produces a hash that matches no order
    string Hash(string token);
}

public sealed record TrackingToken(string Value, string Hash);
