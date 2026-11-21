using ChoyERP.Application.Common.Models;
using ChoyERP.Domain.Entities.Engineering;

namespace ChoyERP.Application.Features.Engineering.Dtos;

public sealed record TechnicalDocumentDto(
    Guid Id,
    string Code,
    string Title,
    string? Description,
    TechnicalDocumentType Type,
    TechnicalDocumentStatus Status,
    Guid? ProjectId,
    string? ProjectCode,
    string? ProjectName,
    Guid? InstallationId,
    string? InstallationCode,
    string? InstallationName,
    Guid? SystemId,
    string? SystemCode,
    string? SystemName,
    string FileName,
    string FileUrl,
    string? ContentType,
    long? FileSizeBytes,
    int Version,
    Guid? IssuedByWorkerId,
    string? IssuedByWorkerName,
    DateOnly IssuedDate,
    Guid? ApprovedByWorkerId,
    string? ApprovedByWorkerName,
    DateOnly? ApprovedDate,
    string? Notes,
    bool IsCurrent,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record CreateTechnicalDocumentRequest(
    string Title,
    string? Description,
    TechnicalDocumentType Type,
    Guid? ProjectId,
    Guid? InstallationId,
    Guid? SystemId,
    string FileName,
    string FileUrl,
    string? ContentType,
    long? FileSizeBytes,
    int? Version,
    Guid? IssuedByWorkerId,
    DateOnly IssuedDate,
    string? Notes);

public sealed record UpdateTechnicalDocumentRequest(
    string Title,
    string? Description,
    TechnicalDocumentType Type,
    Guid? ProjectId,
    Guid? InstallationId,
    Guid? SystemId,
    string FileName,
    string FileUrl,
    string? ContentType,
    long? FileSizeBytes,
    int? Version,
    Guid? IssuedByWorkerId,
    DateOnly IssuedDate,
    string? Notes);

public sealed record SetTechnicalDocumentStatusRequest(
    TechnicalDocumentStatus Status,
    Guid? ApprovedByWorkerId,
    string? Notes);

public sealed class TechnicalDocumentQuery : PaginationQuery
{
    public string? Search { get; set; }

    public Guid? ProjectId { get; set; }

    public Guid? InstallationId { get; set; }

    public Guid? SystemId { get; set; }

    public TechnicalDocumentType? Type { get; set; }

    public TechnicalDocumentStatus? Status { get; set; }

    public string? SortBy { get; set; }

    public bool SortDesc { get; set; }
}
