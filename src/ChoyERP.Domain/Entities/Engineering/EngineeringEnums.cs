namespace ChoyERP.Domain.Entities.Engineering;

/// <summary>Tipo de sistema de refrigeración diseñado por ingeniería.</summary>
public enum RefrigerationSystemType
{
    /// <summary>Cámara frigorífica.</summary>
    ColdRoom = 0,

    /// <summary>Túnel de congelamiento.</summary>
    FreezingTunnel = 1,

    /// <summary>Túnel de enfriamiento.</summary>
    CoolingTunnel = 2,

    /// <summary>Otro tipo de sistema, descrito en la ficha.</summary>
    Other = 3,
}

/// <summary>Estado del ciclo de vida de un sistema de refrigeración.</summary>
public enum RefrigerationSystemStatus
{
    /// <summary>Sistema en borrador, sin diseño definitivo.</summary>
    Draft = 0,

    /// <summary>Diseño de ingeniería en elaboración.</summary>
    InDesign = 1,

    /// <summary>Diseño revisado y aprobado para su ejecución.</summary>
    Approved = 2,

    /// <summary>Sistema montado en la instalación del cliente.</summary>
    Installed = 3,

    /// <summary>Sistema fuera de servicio.</summary>
    Retired = 4,
}

/// <summary>Clasificación de los componentes que integran un sistema.</summary>
public enum SystemComponentType
{
    Compressor = 0,
    Evaporator = 1,
    Condenser = 2,
    ExpansionValve = 3,
    Piping = 4,
    Control = 5,
    Other = 6,
}

/// <summary>Naturaleza de un documento técnico.</summary>
public enum TechnicalDocumentType
{
    /// <summary>Plano de ingeniería.</summary>
    Blueprint = 0,

    /// <summary>Especificación técnica.</summary>
    Specification = 1,

    /// <summary>Memoria de cálculo.</summary>
    Calculation = 2,

    /// <summary>Manual de equipo o de operación.</summary>
    Manual = 3,

    /// <summary>Certificado de materiales o de pruebas.</summary>
    Certificate = 4,

    /// <summary>Informe técnico.</summary>
    Report = 5,

    /// <summary>Otro documento técnico.</summary>
    Other = 6,
}

/// <summary>Estado de vigencia de un documento técnico.</summary>
public enum TechnicalDocumentStatus
{
    /// <summary>Documento en borrador, aún no aprobado.</summary>
    Draft = 0,

    /// <summary>Documento aprobado y vigente.</summary>
    Approved = 1,

    /// <summary>Documento reemplazado u obsoleto.</summary>
    Obsolete = 2,
}
