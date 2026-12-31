namespace TechChallengeWorkshop.Domain.Enums;

public static class ServiceOrderStatusExtensions
{
    public static string ToDisplayName(this ServiceOrderStatusEnum status) => status switch
    {
        ServiceOrderStatusEnum.Received => "Recebida",
        ServiceOrderStatusEnum.UnderDiagnosis => "Em diagnóstico",
        ServiceOrderStatusEnum.AwaitingApproval => "Aguardando aprovação",
        ServiceOrderStatusEnum.InProgress => "Em execução",
        ServiceOrderStatusEnum.Paused => "Pausada",
        ServiceOrderStatusEnum.Completed => "Finalizada",
        ServiceOrderStatusEnum.Delivered => "Entregue",
        _ => status.ToString()
    };
}
