using ChoyERP.Domain.Common;

namespace ChoyERP.Domain.Entities.Maintenance;

/// <summary>
/// Medición manual tomada durante una inspección, por ejemplo temperatura,
/// presión o amperaje. Queda como registro histórico de la visita.
/// </summary>
public class InspectionMeasurement : BaseEntity
{
    public Guid InspectionId { get; set; }

    public EquipmentInspection Inspection { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public decimal Value { get; set; }

    public string? Unit { get; set; }

    public string? Notes { get; set; }
}
