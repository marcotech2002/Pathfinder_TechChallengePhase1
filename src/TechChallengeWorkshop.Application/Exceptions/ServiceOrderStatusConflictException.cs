namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class ServiceOrderStatusConflictException(string message) : ConflictException(message);
