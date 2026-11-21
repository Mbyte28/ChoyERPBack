using ChoyERP.Domain.Common;
using ChoyERP.Domain.Entities.Contracting;
using ChoyERP.Domain.Entities.Installations;
using ChoyERP.Domain.Entities.Workers;

namespace ChoyERP.Domain.Entities.Engineering;

/// <summary>
/// Documento técnico asociado a un proyecto, a una instalación o a un sistema
/// de refrigeración. Conserva los metadatos del archivo y su vigencia; el
/// archivo se almacena fuera del backend y se referencia mediante una URL.
/// </summary>
public class TechnicalDocument : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public TechnicalDocumentType Type { get; set; } = TechnicalDocumentType.Other;

    public TechnicalDocumentStatus Status { get; set; } = TechnicalDocumentStatus.Draft;

    public Guid? ProjectId { get; set; }

    public Project? Project { get; set; }

    public Guid? InstallationId { get; set; }

    public Installation? Installation { get; set; }

    public Guid? SystemId { get; set; }

    public RefrigerationSystem? System { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileUrl { get; set; } = string.Empty;

    public string? ContentType { get; set; }

    public long? FileSizeBytes { get; set; }

    public int Version { get; set; } = 1;

    public Guid? IssuedByWorkerId { get; set; }

    public Worker? IssuedByWorker { get; set; }

    public DateOnly IssuedDate { get; set; }

    public Guid? ApprovedByWorkerId { get; set; }

    public Worker? ApprovedByWorker { get; set; }

    public DateOnly? ApprovedDate { get; set; }

    public string? Notes { get; set; }

    public bool IsCurrent => Status != TechnicalDocumentStatus.Obsolete;
}
