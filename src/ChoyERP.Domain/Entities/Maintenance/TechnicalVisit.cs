using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Workers;

namespace ChoyERP.Domain.Entities.Maintenance;

/// <summary>
/// Visita realizada por un trabajador de CHOY a una instalación, con su motivo y
/// resultado. Agrupa las inspecciones practicadas a los equipos del cliente.
/// </summary>
public class TechnicalVisit : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    public Guid ClientId { get; set; }

    public Client Client { get; set; } = null!;

    public Guid InstallationId { get; set; }

    public Installation Installation { get; set; } = null!;

    public VisitPurpose Purpose { get; set; } = VisitPurpose.Inspection;

    public VisitStatus Status { get; set; } = VisitStatus.Scheduled;

    /// <summary>Fecha acordada para la visita; puede no estar definida al crearla.</summary>
    public DateOnly? ScheduledDate { get; set; }

    /// <summary>Fecha en la que efectivamente se realizó la visita.</summary>
    public DateOnly? VisitDate { get; set; }

    public Guid ResponsibleWorkerId { get; set; }

    public Worker ResponsibleWorker { get; set; } = null!;

    /// <summary>Motivo de la visita.</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>Observaciones generales de la visita.</summary>
    public string? Notes { get; set; }

    /// <summary>Resultado o conclusiones registradas al completar la visita.</summary>
    public string? Result { get; set; }

    public string? CancellationReason { get; set; }

    public ICollection<EquipmentInspection> Inspections { get; set; } = [];

    public bool IsFinal => Status is VisitStatus.Completed or VisitStatus.Cancelled;
}
