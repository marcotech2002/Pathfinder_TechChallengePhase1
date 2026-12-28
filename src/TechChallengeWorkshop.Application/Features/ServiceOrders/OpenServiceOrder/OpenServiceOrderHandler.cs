using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders.OpenServiceOrder;

public sealed class OpenServiceOrderHandler(
    IServiceOrderRepository serviceOrderRepository,
    ICustomerRepository customerRepository,
    IVehicleRepository vehicleRepository,
    IUserRepository userRepository)
{
    public async Task<ServiceOrderResult> HandleAsync(
        OpenServiceOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        if (await customerRepository.GetByIdAsync(command.CustomerId, cancellationToken) is null)
            throw new ValidationException("CustomerId: o cliente informado não existe.");

        var vehicle = await vehicleRepository.GetByIdAsync(command.VehicleId, cancellationToken)
            ?? throw new ValidationException("VehicleId: o veículo informado não existe.");

        if (await userRepository.GetByIdAsync(command.ResponsibleId, cancellationToken) is not { IsActive: true })
            throw new ValidationException("O usuário autenticado não existe ou está inativo.");

        var serviceOrder = new ServiceOrder(command.CustomerId, vehicle, command.ResponsibleId);

        var vehicleServiceOrders = await serviceOrderRepository.GetByVehicleIdAsync(vehicle.Id, cancellationToken);
        if (vehicleServiceOrders.Any(existing => existing.IsOpen))
            throw new VehicleWithOpenServiceOrderException();

        await serviceOrderRepository.AddAsync(serviceOrder, cancellationToken);

        return ServiceOrderResult.FromEntity(serviceOrder);
    }
}
