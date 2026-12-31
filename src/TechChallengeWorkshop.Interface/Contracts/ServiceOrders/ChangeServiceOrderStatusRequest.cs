using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Serialization;

namespace TechChallengeWorkshop.Interface.Contracts.ServiceOrders;

public sealed record ChangeServiceOrderStatusRequest(
    [Required(ErrorMessage = "O status é obrigatório.")]
    [property: JsonConverter(typeof(SingleNameEnumConverter<ServiceOrderStatusEnum>))]
    ServiceOrderStatusEnum? Status);
