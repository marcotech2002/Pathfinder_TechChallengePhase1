using TechChallengeWorkshop.Domain.Common;

namespace TechChallengeWorkshop.Domain.Exceptions
{
    public class VehicleNotFoundException : DomainException
    {
        public VehicleNotFoundException(Guid vehicleId)
            : base($"O veículo de ID '{vehicleId}' não foi encontrado.")
        {
        }
    }

    public class CustomerNotIdentifiedException : DomainException
    {
        public CustomerNotIdentifiedException() : base("O ID do cliente é obrigatório")
    }

}