using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Clients;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Workers;

namespace ChoyERP.Domain.Entities.Engineering;

/// <summary>
/// Diseño de un sistema de refrigeración asociado a un proyecto. Cuando el
/// sistema se ejecuta queda vinculado a la instalación del cliente y conserva
/// sus componentes y documentación técnica.
/// </summary>
public class RefrigerationSystem : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    /// <summary>Proyecto de ingeniería al que pertenece el sistema.</summary>
    public Guid ProjectId { get; set; }

    public Project Project { get; set; } = null!;

    /// <summary>Cliente del proyecto, conservado para consultas y filtros.</summary>
    public Guid ClientId { get; set; }

    public Client Client { get; set; } = null!;

    /// <summary>Instalación donde se montó el sistema, si ya se ejecutó.</summary>
    public Guid? InstallationId { get; set; }

    public Installation? Installation { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public RefrigerationSystemType Type { get; set; } = RefrigerationSystemType.ColdRoom;

    public RefrigerationSystemStatus Status { get; set; } = RefrigerationSystemStatus.Draft;

    /// <summary>Ubicación física dentro de las instalaciones del cliente.</summary>
    public string? Location { get; set; }

    /// <summary>Temperatura de diseño del sistema en grados Celsius.</summary>
    public decimal? DesignTemperatureC { get; set; }

    public decimal? OperatingTemperatureMinC { get; set; }

    public decimal? OperatingTemperatureMaxC { get; set; }

    /// <summary>Capacidad frigorífica instalada en kilovatios.</summary>
    public decimal? CapacityKw { get; set; }

    /// <summary>Refrigerante previsto, por ejemplo R-404A o R-507.</summary>
    public string? RefrigerantType { get; set; }

    /// <summary>Especificaciones generales del sistema.</summary>
    public string? Specifications { get; set; }

    /// <summary>Ingeniero responsable del diseño.</summary>
    public Guid? ResponsibleWorkerId { get; set; }

    public Worker? ResponsibleWorker { get; set; }

    public DateOnly DesignDate { get; set; }

    public DateOnly? ApprovedDate { get; set; }

    public DateOnly? InstalledDate { get; set; }

    public string? Notes { get; set; }

    public ICollection<SystemComponent> Components { get; set; } = [];

    public ICollection<TechnicalDocument> Documents { get; set; } = [];

    public bool IsFinal =>
        Status is RefrigerationSystemStatus.Installed or RefrigerationSystemStatus.Retired;
}
