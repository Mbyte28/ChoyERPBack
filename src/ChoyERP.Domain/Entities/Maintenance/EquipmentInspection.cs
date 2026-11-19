using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Equipment;

namespace ChoyERP.Domain.Entities.Maintenance;

/// <summary>
/// Inspección practicada a un equipo instalado durante una visita técnica. Un
/// equipo solo puede inspeccionarse una vez por visita.
/// </summary>
public class EquipmentInspection : BaseEntity
{
    public Guid VisitId { get; set; }

    public TechnicalVisit Visit { get; set; } = null!;

    public Guid EquipmentId { get; set; }

    public InstalledEquipment Equipment { get; set; } = null!;

    public InspectionResult Result { get; set; } = InspectionResult.Pass;

    public string? Observations { get; set; }

    public ICollection<InspectionMeasurement> Measurements { get; set; } = [];
}
