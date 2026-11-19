namespace ChoyERP.Domain.Entities.Maintenance;

/// <summary>Motivo por el que un trabajador de CHOY visita una instalación.</summary>
public enum VisitPurpose
{
    /// <summary>Visita de mantenimiento preventivo.</summary>
    Preventive = 0,

    /// <summary>Visita de mantenimiento correctivo o reparación.</summary>
    Corrective = 1,

    /// <summary>Inspección técnica sin intervención planificada.</summary>
    Inspection = 2,

    /// <summary>Otro motivo, descrito en el campo de motivo de la visita.</summary>
    Other = 3,
}

/// <summary>Estado del ciclo de vida de una visita técnica.</summary>
public enum VisitStatus
{
    /// <summary>Visita programada, aún no realizada.</summary>
    Scheduled = 0,

    /// <summary>Visita realizada con su resultado registrado.</summary>
    Completed = 1,

    /// <summary>Visita anulada antes de realizarse.</summary>
    Cancelled = 2,
}

/// <summary>Resultado de inspeccionar un equipo durante una visita.</summary>
public enum InspectionResult
{
    /// <summary>El equipo funciona correctamente y no requiere acciones.</summary>
    Pass = 0,

    /// <summary>El equipo funciona, pero se detectaron observaciones a corregir.</summary>
    PassWithObservations = 1,

    /// <summary>El equipo presenta una falla que impide su operación normal.</summary>
    Fail = 2,
}

/// <summary>Frecuencia de un plan de mantenimiento preventivo.</summary>
public enum MaintenanceFrequency
{
    /// <summary>Cada mes.</summary>
    Monthly = 0,

    /// <summary>Cada tres meses.</summary>
    Quarterly = 1,

    /// <summary>Cada seis meses.</summary>
    Semiannual = 2,

    /// <summary>Cada doce meses.</summary>
    Annual = 3,

    /// <summary>Intervalo personalizado expresado en días.</summary>
    Custom = 4,
}

/// <summary>Naturaleza de la orden de trabajo.</summary>
public enum WorkOrderType
{
    /// <summary>Mantenimiento preventivo programado.</summary>
    Preventive = 0,

    /// <summary>Mantenimiento correctivo o reparación por una falla.</summary>
    Corrective = 1,
}

/// <summary>Estado del ciclo de vida de una orden de trabajo.</summary>
public enum WorkOrderStatus
{
    /// <summary>Orden creada y pendiente de programación.</summary>
    Open = 0,

    /// <summary>Orden con fecha y técnico asignados.</summary>
    Scheduled = 1,

    /// <summary>Trabajos de mantenimiento en curso.</summary>
    InProgress = 2,

    /// <summary>Orden terminada y documentada.</summary>
    Completed = 3,

    /// <summary>Orden anulada antes de completarse.</summary>
    Cancelled = 4,
}
