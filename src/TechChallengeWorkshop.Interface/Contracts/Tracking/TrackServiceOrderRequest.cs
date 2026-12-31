namespace TechChallengeWorkshop.Interface.Contracts.Tracking;

// The token goes in the body, not in the URL, so it is not written to server, proxy or browser logs.
// No validation attributes: a missing or malformed token gets the same 404 as an unknown one
public sealed record TrackServiceOrderRequest(string? Token);
