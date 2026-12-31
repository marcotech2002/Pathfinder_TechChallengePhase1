namespace TechChallengeWorkshop.Domain.Entities;

// Input of ServiceOrder.RecordDiagnosis: a catalog service the mechanic found necessary and how many times
public sealed record DiagnosedService(CatalogService Service, int Quantity);

// Input of ServiceOrder.RecordDiagnosis: a part or consumable the mechanic found necessary and how much of it
public sealed record DiagnosedPart(PartConsumable Part, decimal Quantity);
