using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Exceptions;

namespace TechChallengeWorkshop.Application.Features.ServiceOrders.ChangeServiceOrderStatus;

public sealed class ChangeServiceOrderStatusHandler(
    IServiceOrderRepository serviceOrderRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
{
    public async Task<ServiceOrderResult?> HandleAsync(
        ChangeServiceOrderStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        if (await userRepository.GetByIdAsync(command.ResponsibleId, cancellationToken) is not { IsActive: true })
            throw new ValidationException("O usuário autenticado não existe ou está inativo.");

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        var serviceOrder = await serviceOrderRepository.GetByIdForUpdateAsync(command.ServiceOrderId, cancellationToken);
        if (serviceOrder is null)
            return null;

        try
        {
            serviceOrder.ChangeStatus(command.Status, command.ResponsibleId);
        }
        catch (InvalidServiceOrderStatusTransitionException exception)
        {
            throw new ServiceOrderStatusConflictException(exception.Message);
        }

        await unitOfWork.CommitAsync(cancellationToken);

        return ServiceOrderResult.FromEntity(serviceOrder);
    }
}
