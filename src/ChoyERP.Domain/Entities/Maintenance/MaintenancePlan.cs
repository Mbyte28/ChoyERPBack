using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Equipment;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Workers;

namespace ChoyERP.Domain.Entities.Maintenance;

/// <summary>
/// Programación de mantenimiento preventivo para una instalación o para un
/// equipo concreto. <see cref="NextDueDate"/> avanza al completar una orden de
/// trabajo vinculada al plan.
/// </summary>
public class MaintenancePlan : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    public Guid ClientId { get; set; }

    public Client Client { get; set; } = null!;

    /// <summary>Instalación donde se ejecuta el plan.</summary>
    public Guid InstallationId { get; set; }

    public Installation Installation { get; set; } = null!;

    /// <summary>Equipo concreto; si es nulo el plan cubre toda la instalación.</summary>
    public Guid? EquipmentId { get; set; }

    public InstalledEquipment? Equipment { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public MaintenanceFrequency Frequency { get; set; } = MaintenanceFrequency.Monthly;

    /// <summary>Intervalo en días cuando la frecuencia es <c>Custom</c>.</summary>
    public int? IntervalDays { get; set; }

    public DateOnly StartDate { get; set; }

    /// <summary>Próxima fecha en la que corresponde ejecutar el mantenimiento.</summary>
    public DateOnly NextDueDate { get; set; }

    /// <summary>Fecha opcional en la que termina la vigencia del plan.</summary>
    public DateOnly? EndDate { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid ResponsibleWorkerId { get; set; }

    public Worker ResponsibleWorker { get; set; } = null!;

    public string? Notes { get; set; }

    public ICollection<WorkOrder> WorkOrders { get; set; } = [];

    public bool IsOverdue(DateOnly today) => IsActive && NextDueDate < today;
}
