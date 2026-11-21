using ChoyERP.Application.Features.Engineering.Dtos;
using ChoyERP.Domain.Entities.Engineering;

namespace ChoyERP.Application.Features.Engineering;

internal static class EngineeringMappings
{
    public static RefrigerationSystemDto ToDto(this RefrigerationSystem system) =>
        new(
            system.Id,
            system.Code,
            system.ProjectId,
            system.Project.Code,
            system.Project.Name,
            system.ClientId,
            system.Client.Name,
            system.InstallationId,
            system.Installation?.Code,
            system.Installation?.Name,
            system.Name,
            system.Description,
            system.Type,
            system.Status,
            system.Location,
            system.DesignTemperatureC,
            system.OperatingTemperatureMinC,
            system.OperatingTemperatureMaxC,
            system.CapacityKw,
            system.RefrigerantType,
            system.Specifications,
            system.ResponsibleWorkerId,
            system.ResponsibleWorker?.FullName,
            system.DesignDate,
            system.ApprovedDate,
            system.InstalledDate,
            system.Notes,
            system.Components
                .OrderBy(component => component.Type)
                .ThenBy(component => component.Name)
                .Select(component => component.ToDto())
                .ToArray(),
            system.Documents.Count,
            system.CreatedAt,
            system.UpdatedAt);

    public static SystemComponentDto ToDto(this SystemComponent component) =>
        new(
            component.Id,
            component.SystemId,
            component.InventoryItemId,
            component.InventoryItem?.Code,
            component.InventoryItem?.Name,
            component.Name,
            component.Type,
            component.Brand,
            component.Model,
            component.SerialNumber,
            component.Quantity,
            component.Unit,
            component.Capacity,
            component.Specifications,
            component.Notes);

    public static TechnicalDocumentDto ToDto(this TechnicalDocument document) =>
        new(
            document.Id,
            document.Code,
            document.Title,
            document.Description,
            document.Type,
            document.Status,
            document.ProjectId,
            document.Project?.Code,
            document.Project?.Name,
            document.InstallationId,
            document.Installation?.Code,
            document.Installation?.Name,
            document.SystemId,
            document.System?.Code,
            document.System?.Name,
            document.FileName,
            document.FileUrl,
            document.ContentType,
            document.FileSizeBytes,
            document.Version,
            document.IssuedByWorkerId,
            document.IssuedByWorker?.FullName,
            document.IssuedDate,
            document.ApprovedByWorkerId,
            document.ApprovedByWorker?.FullName,
            document.ApprovedDate,
            document.Notes,
            document.IsCurrent,
            document.CreatedAt,
            document.UpdatedAt);
}
