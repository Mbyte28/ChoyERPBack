using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Equipment;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Workers;

namespace ChoyERP.Domain.Entities.Maintenance;

/// <summary>
/// Orden de trabajo de mantenimiento preventivo o correctivo. Registra la
/// programación, el diagnóstico, las actividades ejecutadas y los repuestos
/// consumidos, que descuentan inventario al completar la orden.
/// </summary>
public class WorkOrder : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    public WorkOrderType Type { get; set; } = WorkOrderType.Corrective;

    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Open;

    public RequestPriority Priority { get; set; } = RequestPriority.Normal;

    public Guid ClientId { get; set; }

    public Client Client { get; set; } = null!;

    public Guid InstallationId { get; set; }

    public Installation Installation { get; set; } = null!;

    /// <summary>Equipo afectado; si es nulo la orden cubre la instalación completa.</summary>
    public Guid? EquipmentId { get; set; }

    public InstalledEquipment? Equipment { get; set; }

    /// <summary>Plan de mantenimiento que originó la orden, si corresponde.</summary>
    public Guid? MaintenancePlanId { get; set; }

    public MaintenancePlan? MaintenancePlan { get; set; }

    /// <summary>Fecha en la que se reportó la incidencia o se solicitó el trabajo.</summary>
    public DateOnly ReportedDate { get; set; }

    public DateOnly? ScheduledDate { get; set; }

    public DateOnly? StartedDate { get; set; }

    public DateOnly? CompletedDate { get; set; }

    public Guid AssignedWorkerId { get; set; }

    public Worker AssignedWorker { get; set; } = null!;

    public string Title { get; set; } = string.Empty;

    /// <summary>Descripción del trabajo o del problema reportado.</summary>
    public string? Description { get; set; }

    /// <summary>Diagnóstico técnico registrado al completar la orden.</summary>
    public string? Diagnosis { get; set; }

    /// <summary>Solución aplicada al equipo o a la instalación.</summary>
    public string? Solution { get; set; }

    /// <summary>Actividades ejecutadas durante la intervención.</summary>
    public string? Activities { get; set; }

    public string? CancellationReason { get; set; }

    public string? Notes { get; set; }

    public ICollection<WorkOrderPart> Parts { get; set; } = [];

    public bool IsFinal => Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled;

    public bool IsOverdue(DateOnly today) =>
        Status is WorkOrderStatus.Open or WorkOrderStatus.Scheduled or WorkOrderStatus.InProgress
        && ScheduledDate is not null
        && ScheduledDate < today;
}
