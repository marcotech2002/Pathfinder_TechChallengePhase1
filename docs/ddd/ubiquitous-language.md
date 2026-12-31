# Ubiquitous Language and Glossary

Terms used by the workshop, DDD documentation, and code. The same concept should be represented consistently across all three.

## Glossary

| Term | Definition | Code name |
|---|---|---|
| Service Order (OS) | Record of a vehicle service from check-in through delivery. It is the system's central aggregate. | `OrdemDeServico` |
| Service Order Number | Human-readable identifier used by the customer to check progress. | `NumeroOS` |
| Service Order Status | Current stage: Received, Under Diagnosis, Awaiting Approval, In Progress, Paused, Completed, or Delivered. | `StatusOS` |
| Status History | Record of each status change, including date, time, and user. | `HistoricoStatus` |
| Customer | Individual or company that owns the vehicle, identified by CPF or CNPJ. | `Cliente` |
| Document | CPF (individual) or CNPJ (company) with valid check digits. | `Documento` |
| Vehicle | Customer-owned vehicle identified by its license plate, make, model, and year. | `Veiculo` |
| License Plate | Vehicle identifier in either the legacy format (AAA-9999) or Mercosur format (AAA9A99). | `Placa` |
| Service | A workshop catalog offering (for example, an oil change or wheel alignment), with a price and estimated duration. The code uses `CatalogService` because “service” has another DDD meaning (domain service and application service). | `CatalogService` |
| Part | Component replaced in a vehicle (for example, a filter or brake pad). Tracked in inventory. | `PartConsumable` (type `Part`) |
| Consumable | Material consumed during service (for example, oil, fluid, or grease). Tracked in inventory. | `PartConsumable` (type `Consumable`) |
| Service Order Service Item | A catalog service added to a service order by the diagnosis, with its quantity and the catalog price copied at diagnosis time. It is created without a quotation; the quotation includes it later. | `ServiceOrderServiceItem` |
| Service Order Part/Consumable Item | A part or consumable added to a service order by the diagnosis, with its quantity and the catalog unit price copied at diagnosis time. It is created without a quotation; the quotation includes it later. | `ServiceOrderPartItem` |
| Diagnosis | Mechanic's assessment that determines the required services and parts. It consists of the technical conclusion (one text per service order) and the service and part/consumable items it requires. It can be recorded while the service order is Received or Under Diagnosis, before the quotation; recording it again replaces the previous one. Recording a diagnosis neither changes the status nor starts any repair. | `ServiceOrder.Diagnosis` (command `RecordDiagnosis`), status `EM_DIAGNOSTICO` |
| Quotation | Total service order amount calculated from its items and sent to the customer for approval. Each submission creates a new version; submitted versions are immutable. | `Orcamento` (type `INICIAL`) |
| Quotation Version | Sequential quotation number within a service order. A BRL 500 quotation remains BRL 500 even when a later version is BRL 700. | `Orcamento.versao` |
| Quotation Item | Immutable copy of a service order item (description, quantity, unit price, and subtotal) stored in a quotation version. | `ItemOrcamento` |
| Revised Quotation | New quotation version created after a rejection and submitted to the customer again. The previous version remains in history. | `Orcamento` (type `REVISADO`) |
| Additional Repair Quotation | New quotation for repairs discovered while work is in progress. | `Orcamento` (type `REPARO_ADICIONAL`) |
| Additional Repair | Issue discovered during service that requires new customer authorization. The service order is paused until the additional repair quotation is approved. | event `ReparoAdicionalIdentificado` |
| Approval | Customer authorization to perform the work in the quotation. | `AprovarOrcamento` |
| Rejection | Customer refusal, with the reason recorded. The service order remains Awaiting Approval, and the quotation may be revised. | `RejeitarOrcamento` |
| Tracking Token | Hard-to-guess code a customer uses to check a service order without exposing CPF/CNPJ. | `TokenAcompanhamento` |
| Insufficient Inventory | Situation in which reserving parts fails because available stock is below the required quantity. The Manager is notified, and the service order waits for the part. | event `EstoqueInsuficienteIdentificado` |
| Work Execution | Work performed by a mechanic after approval. | status `EM_EXECUCAO` |
| Paused Service Order | Work interrupted because of an additional repair or an issue reported by the customer or mechanic. The service order returns to In Progress when the issue is resolved or the new quotation is approved. | status `PAUSADA` |
| Inventory Balance | Stock balance for a part or consumable: physical, reserved, and available quantities. It is a separate aggregate from `PartConsumable`. | `InventoryBalance` |
| Inventory Reservation | Allocation of parts to an approved service order without removing them from inventory. Status: active, consumed, or cancelled. | `ReservaEstoque` (command `ReservarPecas`) |
| Inventory Deduction | Final removal of reserved parts when work is completed. | `BaixarEstoque` |
| Available Stock | Physical stock minus reserved quantity. | `InventoryBalance.AvailableQuantity` |
| Minimum Stock | Threshold below which the Manager is notified to replenish inventory. | `InventoryBalance.MinimumStock` |
| Inventory Movement | Record of inventory receipt, issue, reservation, release, or adjustment. | `MovimentacaoEstoque` |
| Money | Non-negative monetary amount denominated in Brazilian reais (BRL). Used for prices, subtotals, and totals. | `Dinheiro` |
| Quantity | Number of part or consumable units, greater than or equal to zero, with up to three decimal places. | `Quantity` |
| Address | Customer address (postal code, street, number, city, and state). Optional. | `Endereco` |
| Execution Time | Time interval between the start and end of service order work. | `PeriodoExecucao` |
| Average Execution Time | Average execution duration for completed service orders, by service and overall. | `TempoMedioExecucao` |
| Delivery | Return of the vehicle to the customer. Closes the service order. | status `ENTREGUE` |
| User | Employee account for administrative APIs, with an email address, password stored as a hash, and one role: Attendant, Mechanic, or Manager. Inactive users cannot sign in. Customers do not have user accounts. | `User` |
| Attendant | Employee who receives the customer, opens a service order, and records vehicle delivery. | role `Attendant` |
| Mechanic | Employee who diagnoses and performs the work. | role `Mechanic` |
| Manager | Person responsible for records, inventory, and performance monitoring. | role `Manager` |

## Terms to Avoid

| Avoid | Use instead |
|---|---|
| Order, ticket, case | Service Order |
| Car | Vehicle |
| Product, material | Part or Consumable |
| Quote, proposal | Quotation |
| Finished / ready (when referring to a service order status) | Completed |
| “Service order created” | “Service order received” |
| “Diagnosis performed” | “Diagnosis completed” |
| `Peca` by itself, `ItemOrdemDeServico` | `PecaInsumo`, `ServiceOrderServiceItem`, or `ServiceOrderPartItem` |
