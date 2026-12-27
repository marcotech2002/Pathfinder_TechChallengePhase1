using System.ComponentModel.DataAnnotations;

namespace TechChallengeWorkshop.Application.Exceptions;

public sealed class ServiceOrderReferenceNotFoundException()
    : ValidationException("O cliente, o veículo ou o usuário informado não existe mais.");
