using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Inventory;

namespace ChoyERP.Domain.Entities.Maintenance;

/// <summary>
/// Repuesto o material consumido en una orden de trabajo. El costo unitario se
/// congela al completar la orden y la salida se registra en el kardex.
/// </summary>
public class WorkOrderPart : BaseEntity
{
    public Guid WorkOrderId { get; set; }

    public WorkOrder WorkOrder { get; set; } = null!;

    public Guid InventoryItemId { get; set; }

    public InventoryItem InventoryItem { get; set; } = null!;

    public decimal Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public string? Notes { get; set; }

    public decimal TotalCost => Quantity * UnitCost;
}
