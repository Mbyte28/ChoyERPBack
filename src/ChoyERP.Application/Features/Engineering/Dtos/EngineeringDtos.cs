using ChoyERP.Application.Common.Models;
using ChoyERP.Domain.Entities.Engineering;

namespace ChoyERP.Application.Features.Engineering.Dtos;

public sealed record RefrigerationSystemDto(
    Guid Id,
    string Code,
    Guid ProjectId,
    string ProjectCode,
    string ProjectName,
    Guid ClientId,
    string ClientName,
    Guid? InstallationId,
    string? InstallationCode,
    string? InstallationName,
    string Name,
    string? Description,
    RefrigerationSystemType Type,
    RefrigerationSystemStatus Status,
    string? Location,
    decimal? DesignTemperatureC,
    decimal? OperatingTemperatureMinC,
    decimal? OperatingTemperatureMaxC,
    decimal? CapacityKw,
    string? RefrigerantType,
    string? Specifications,
    Guid? ResponsibleWorkerId,
    string? ResponsibleWorkerName,
    DateOnly DesignDate,
    DateOnly? ApprovedDate,
    DateOnly? InstalledDate,
    string? Notes,
    IReadOnlyList<SystemComponentDto> Components,
    int DocumentCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record SystemComponentDto(
    Guid Id,
    Guid SystemId,
    Guid? InventoryItemId,
    string? InventoryItemCode,
    string? InventoryItemName,
    string Name,
    SystemComponentType Type,
    string? Brand,
    string? Model,
    string? SerialNumber,
    decimal Quantity,
    string? Unit,
    string? Capacity,
    string? Specifications,
    string? Notes);

public sealed record CreateRefrigerationSystemRequest(
    Guid ProjectId,
    Guid? InstallationId,
    string Name,
    string? Description,
    RefrigerationSystemType Type,
    string? Location,
    decimal? DesignTemperatureC,
    decimal? OperatingTemperatureMinC,
    decimal? OperatingTemperatureMaxC,
    decimal? CapacityKw,
    string? RefrigerantType,
    string? Specifications,
    Guid? ResponsibleWorkerId,
    DateOnly DesignDate,
    string? Notes);

public sealed record UpdateRefrigerationSystemRequest(
    Guid? InstallationId,
    string Name,
    string? Description,
    RefrigerationSystemType Type,
    string? Location,
    decimal? DesignTemperatureC,
    decimal? OperatingTemperatureMinC,
    decimal? OperatingTemperatureMaxC,
    decimal? CapacityKw,
    string? RefrigerantType,
    string? Specifications,
    Guid? ResponsibleWorkerId,
    DateOnly DesignDate,
    string? Notes);

public sealed record SetRefrigerationSystemStatusRequest(
    RefrigerationSystemStatus Status,
    Guid? InstallationId,
    string? Notes);

public sealed record CreateSystemComponentRequest(
    Guid? InventoryItemId,
    string Name,
    SystemComponentType Type,
    string? Brand,
    string? Model,
    string? SerialNumber,
    decimal Quantity,
    string? Unit,
    string? Capacity,
    string? Specifications,
    string? Notes);

public sealed record UpdateSystemComponentRequest(
    Guid? InventoryItemId,
    string Name,
    SystemComponentType Type,
    string? Brand,
    string? Model,
    string? SerialNumber,
    decimal Quantity,
    string? Unit,
    string? Capacity,
    string? Specifications,
    string? Notes);

public sealed class RefrigerationSystemQuery : PaginationQuery
{
    public string? Search { get; set; }

    public Guid? ProjectId { get; set; }

    public Guid? ClientId { get; set; }

    public Guid? InstallationId { get; set; }

    public RefrigerationSystemStatus? Status { get; set; }

    public RefrigerationSystemType? Type { get; set; }

    public Guid? ResponsibleWorkerId { get; set; }

    public string? SortBy { get; set; }

    public bool SortDesc { get; set; }
}
