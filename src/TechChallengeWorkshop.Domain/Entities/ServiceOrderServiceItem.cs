using TechChallengeWorkshop.Domain.Common;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Domain.Entities;

// Table "os_servico" in the ERD: a catalog service diagnosed on a service order.
// It belongs to the ServiceOrder aggregate and is created only through ServiceOrder.RecordDiagnosis.
// The execution columns (responsible, start and end dates) belong to the execution issues, not to the diagnosis
public sealed class ServiceOrderServiceItem : Entity
{
    public Guid ServiceOrderId { get; private set; }

    public Guid CatalogServiceId { get; private set; }

    // Filled when a quote includes the item (issues #22 and #23). A diagnosis alone never links a quote
    public Guid? QuoteId { get; private set; }

    // SMALLINT in the ERD
    public short Quantity { get; private set; }

    // Copy of the catalog price at diagnosis time, so later catalog changes do not alter the quote
    public Money UnitPrice { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    private ServiceOrderServiceItem()
    {
    }

    internal ServiceOrderServiceItem(Guid serviceOrderId, CatalogService service, short quantity)
    {
        ServiceOrderId = serviceOrderId;
        CatalogServiceId = service.Id;
        Quantity = quantity;
        UnitPrice = service.Price;
        CreatedAt = DateTime.UtcNow;
    }
}
