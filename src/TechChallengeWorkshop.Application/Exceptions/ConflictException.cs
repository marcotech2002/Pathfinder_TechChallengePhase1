namespace TechChallengeWorkshop.Application.Exceptions;

// The request is valid but clashes with data that already exists (HTTP 409)
public class ConflictException(string message) : Exception(message);
