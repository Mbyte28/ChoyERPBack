using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Inventory;

namespace ChoyERP.Domain.Entities.Engineering;

/// <summary>
/// Componente o equipo que integra un sistema de refrigeración, con sus datos
/// técnicos y su vínculo opcional con el catálogo de almacén.
/// </summary>
public class SystemComponent : BaseEntity
{
    public Guid SystemId { get; set; }

    public RefrigerationSystem System { get; set; } = null!;

    /// <summary>Artículo de almacén que identifica el componente, si existe.</summary>
    public Guid? InventoryItemId { get; set; }

    public InventoryItem? InventoryItem { get; set; }

    public string Name { get; set; } = string.Empty;

    public SystemComponentType Type { get; set; } = SystemComponentType.Other;

    public string? Brand { get; set; }

    public string? Model { get; set; }

    public string? SerialNumber { get; set; }

    public decimal Quantity { get; set; } = 1m;

    public string? Unit { get; set; }

    /// <summary>Capacidad expresada libremente, por ejemplo "5 TR" o "10 kW".</summary>
    public string? Capacity { get; set; }

    public string? Specifications { get; set; }

    public string? Notes { get; set; }
}
