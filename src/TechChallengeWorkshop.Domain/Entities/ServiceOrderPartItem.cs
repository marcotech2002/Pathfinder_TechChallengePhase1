using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities;

// Table "os_peca_insumo" in the ERD: a part or consumable diagnosed on a service order.
// It belongs to the ServiceOrder aggregate and is created only through ServiceOrder.RecordDiagnosis
public sealed class ServiceOrderPartItem : Entity
{
    public Guid ServiceOrderId { get; private set; }

    public Guid PartConsumableId { get; private set; }

    // Filled when a quote includes the item (issues #22 and #23). A diagnosis alone never links a quote
    public Guid? QuoteId { get; private set; }

    // NUMERIC(10,3) in the ERD
    public Quantity Quantity { get; private set; } = null!;

    // Copy of the catalog price at diagnosis time, so later catalog changes do not alter the quote
    public Money UnitPrice { get; private set; } = null!;

    private ServiceOrderPartItem()
    {
    }

    internal ServiceOrderPartItem(Guid serviceOrderId, PartConsumable part, Quantity quantity)
    {
        ServiceOrderId = serviceOrderId;
        PartConsumableId = part.Id;
        Quantity = quantity;
        UnitPrice = part.Price;
    }
}
