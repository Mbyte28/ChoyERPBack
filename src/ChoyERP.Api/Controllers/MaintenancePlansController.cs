using ChoyERP.Api.Authorization;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Common.Security;
using ChoyERP.Application.Features.Maintenance;
using ChoyERP.Application.Features.Maintenance.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChoyERP.Api.Controllers;

/// <summary>Planes de mantenimiento preventivo por instalación o equipo.</summary>
[ApiController]
[Authorize]
[Route("api/maintenance/plans")]
[Produces("application/json")]
public sealed class MaintenancePlansController(
    MaintenancePlanService planService,
    WorkOrderService workOrderService) : ControllerBase
{
    /// <summary>
    /// Lista planes con paginación, búsqueda y filtros por vigencia, frecuencia,
    /// cliente, instalación, equipo, vencimiento y rango de próxima fecha.
    /// </summary>
    [HttpGet]
    [HasPermission(Permissions.Maintenance.Read)]
    [ProducesResponseType<PagedResult<MaintenancePlanDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResult<MaintenancePlanDto>>> GetAll(
        [FromQuery] MaintenancePlanQuery query,
        CancellationToken cancellationToken) =>
        Ok(await planService.GetPagedAsync(query, cancellationToken));

    /// <summary>Obtiene un plan con su cliente, instalación, equipo y responsable.</summary>
    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Maintenance.Read)]
    [ProducesResponseType<MaintenancePlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenancePlanDto>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await planService.GetByIdAsync(id, cancellationToken));

    /// <summary>
    /// Crea un plan de mantenimiento preventivo sobre una instalación o un
    /// equipo. El código se genera automáticamente con el prefijo MNT-.
    /// </summary>
    [HttpPost]
    [HasPermission(Permissions.Maintenance.Create)]
    [ProducesResponseType<MaintenancePlanDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MaintenancePlanDto>> Create(
        [FromBody] CreateMaintenancePlanRequest request,
        CancellationToken cancellationToken)
    {
        var plan = await planService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = plan.Id }, plan);
    }

    /// <summary>Edita el alcance, la frecuencia y la programación del plan.</summary>
    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Maintenance.Update)]
    [ProducesResponseType<MaintenancePlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MaintenancePlanDto>> Update(
        Guid id,
        [FromBody] UpdateMaintenancePlanRequest request,
        CancellationToken cancellationToken) =>
        Ok(await planService.UpdateAsync(id, request, cancellationToken));

    /// <summary>Activa o desactiva un plan de mantenimiento.</summary>
    [HttpPatch("{id:guid}/status")]
    [HasPermission(Permissions.Maintenance.Deactivate)]
    [ProducesResponseType<MaintenancePlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaintenancePlanDto>> SetStatus(
        Guid id,
        [FromBody] SetMaintenancePlanStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await planService.SetStatusAsync(id, request.IsActive, cancellationToken));

    /// <summary>
    /// Genera una orden de trabajo preventiva a partir del plan. Si no se indica
    /// fecha se usa la próxima fecha del plan (o la fecha actual si ya venció) y,
    /// si no se indica responsable, el trabajador asignado al plan. Un plan solo
    /// admite una orden activa.
    /// </summary>
    [HttpPost("{id:guid}/work-orders")]
    [HasPermission(Permissions.WorkOrders.Create)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> CreateWorkOrder(
        Guid id,
        [FromBody] CreatePlanWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await workOrderService.CreateFromPlanAsync(id, request, cancellationToken);
        return CreatedAtAction(
            nameof(WorkOrdersController.GetById),
            nameof(WorkOrdersController),
            new { id = order.Id },
            order);
    }
}
