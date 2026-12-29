using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Features.InventoryBalances;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.InventoryMovements.WriteOffInventory;

public sealed class WriteOffInventoryHandler(
    IPartConsumableRepository partConsumableRepository,
    IInventoryBalanceRepository inventoryBalanceRepository,
    IInventoryMovementRepository inventoryMovementRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
{
    // Returns null when the part or consumable does not exist
    public async Task<RecordedMovementResult?> HandleAsync(
        WriteOffInventoryCommand command,
        CancellationToken cancellationToken = default)
    {
        // The domain already supports it, but there are no reservations to check it against until Issue #16
        if (command.ReservedQuantity != 0)
            throw new ValidationException("ReservedQuantity: a baixa de quantidade reservada ainda não está disponível; informe zero.");

        var quantity = new Quantity(command.Quantity);
        var reservedQuantity = new Quantity(command.ReservedQuantity);

        var partConsumable = await partConsumableRepository.GetByIdAsync(command.PartConsumableId, cancellationToken);
        if (partConsumable is null)
            return null;

        partConsumable.EnsureActive();

        if (await userRepository.GetByIdAsync(command.ResponsibleId, cancellationToken) is not { IsActive: true })
            throw new ValidationException("O usuário autenticado não existe ou está inativo.");

        // Without an inventory record nothing is available, so the empty balance refuses the write-off
        var balance = await inventoryBalanceRepository.GetByPartConsumableIdForUpdateAsync(
            command.PartConsumableId,
            cancellationToken) ?? InventoryBalance.Empty(command.PartConsumableId);

        var movement = balance.WriteOff(quantity, reservedQuantity, command.Reason, command.ResponsibleId);
        inventoryMovementRepository.Add(movement);

        // One commit, one transaction: the balance and the history are saved together or not at all
        await unitOfWork.CommitAsync(cancellationToken);

        return new RecordedMovementResult(
            InventoryMovementResult.FromEntity(movement),
            InventoryBalanceResult.FromEntities(partConsumable, balance));
    }
}
