using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Features.InventoryBalances;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.Exceptions;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Application.Features.InventoryMovements.RegisterInventoryMovement;

public sealed class RegisterInventoryMovementHandler(
    IPartConsumableRepository partConsumableRepository,
    IInventoryBalanceRepository inventoryBalanceRepository,
    IInventoryMovementRepository inventoryMovementRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork)
{
    // Returns null when the part or consumable does not exist
    public async Task<RecordedMovementResult?> HandleAsync(
        RegisterInventoryMovementCommand command,
        CancellationToken cancellationToken = default)
    {
        var quantity = new Quantity(command.Quantity);

        var partConsumable = await partConsumableRepository.GetByIdAsync(command.PartConsumableId, cancellationToken);
        if (partConsumable is null)
            return null;

        // An inactive item can still receive stock, but not lose it
        if (command.Type != InventoryMovementTypeEnum.Entry)
            partConsumable.EnsureActive();

        if (await userRepository.GetByIdAsync(command.ResponsibleId, cancellationToken) is not { IsActive: true })
            throw new ValidationException("O usuário autenticado não existe ou está inativo.");

        var storedBalance = await inventoryBalanceRepository.GetByPartConsumableIdForUpdateAsync(
            command.PartConsumableId,
            cancellationToken);
        var balance = storedBalance ?? InventoryBalance.Empty(command.PartConsumableId);

        var movement = command.Type switch
        {
            InventoryMovementTypeEnum.Entry =>
                balance.RegisterEntry(quantity, command.Reason, command.ResponsibleId),
            InventoryMovementTypeEnum.Exit =>
                balance.RegisterExit(quantity, command.Reason, command.ResponsibleId),
            _ => throw new InvalidInventoryMovementTypeException()
        };

        // The first entry of an item creates its inventory record
        if (storedBalance is null)
            inventoryBalanceRepository.Add(balance);
        inventoryMovementRepository.Add(movement);

        // One commit, one transaction: the balance and the history are saved together or not at all
        await unitOfWork.CommitAsync(cancellationToken);

        return new RecordedMovementResult(
            InventoryMovementResult.FromEntity(movement),
            InventoryBalanceResult.FromEntities(partConsumable, balance));
    }
}
