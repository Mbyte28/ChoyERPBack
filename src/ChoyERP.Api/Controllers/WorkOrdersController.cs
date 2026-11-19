using ChoyERP.Api.Authorization;
using ChoyERP.Application.Common.Models;
using ChoyERP.Application.Common.Security;
using ChoyERP.Application.Features.Maintenance;
using ChoyERP.Application.Features.Maintenance.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChoyERP.Api.Controllers;

/// <summary>
/// Órdenes de trabajo de mantenimiento preventivo y correctivo, con sus
/// repuestos y el consumo de inventario asociado.
/// </summary>
[ApiController]
[Authorize]
[Route("api/work-orders")]
[Produces("application/json")]
public sealed class WorkOrdersController(WorkOrderService workOrderService) : ControllerBase
{
    /// <summary>
    /// Lista órdenes con paginación, búsqueda y filtros por estado, tipo,
    /// prioridad, cliente, instalación, equipo, plan, responsable, vencimiento
    /// y rango de fecha programada.
    /// </summary>
    [HttpGet]
    [HasPermission(Permissions.WorkOrders.Read)]
    [ProducesResponseType<PagedResult<WorkOrderDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PagedResult<WorkOrderDto>>> GetAll(
        [FromQuery] WorkOrderQuery query,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.GetPagedAsync(query, cancellationToken));

    /// <summary>Obtiene una orden con sus repuestos y datos de consumo.</summary>
    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.WorkOrders.Read)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkOrderDto>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.GetByIdAsync(id, cancellationToken));

    /// <summary>
    /// Crea una orden preventiva o correctiva. Una orden preventiva puede
    /// vincularse a un plan; en ese caso hereda instalación, equipo y
    /// responsable del plan. El código se genera con el prefijo OT-.
    /// </summary>
    [HttpPost]
    [HasPermission(Permissions.WorkOrders.Create)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> Create(
        [FromBody] CreateWorkOrderRequest request,
        CancellationToken cancellationToken)
    {
        var order = await workOrderService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>Edita una orden abierta o programada.</summary>
    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.WorkOrders.Update)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> Update(
        Guid id,
        [FromBody] UpdateWorkOrderRequest request,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.UpdateAsync(id, request, cancellationToken));

    /// <summary>Programa o reprograma la fecha y el responsable de la orden.</summary>
    [HttpPost("{id:guid}/schedule")]
    [HasPermission(Permissions.WorkOrders.Schedule)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> Schedule(
        Guid id,
        [FromBody] ScheduleWorkOrderRequest request,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.ScheduleAsync(id, request, cancellationToken));

    /// <summary>Inicia la ejecución de la orden y registra la fecha de inicio.</summary>
    [HttpPost("{id:guid}/start")]
    [HasPermission(Permissions.WorkOrders.Start)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> Start(
        Guid id,
        [FromBody] StartWorkOrderRequest request,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.StartAsync(id, request, cancellationToken));

    /// <summary>
    /// Completa una orden en curso registrando diagnóstico, solución y
    /// actividades. Descuenta del almacén los repuestos utilizados, genera los
    /// movimientos de salida y avanza la próxima fecha del plan asociado.
    /// </summary>
    [HttpPost("{id:guid}/complete")]
    [HasPermission(Permissions.WorkOrders.Complete)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> Complete(
        Guid id,
        [FromBody] CompleteWorkOrderRequest request,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.CompleteAsync(id, request, cancellationToken));

    /// <summary>Anula una orden que aún no ha sido completada.</summary>
    [HttpPost("{id:guid}/cancel")]
    [HasPermission(Permissions.WorkOrders.Cancel)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> Cancel(
        Guid id,
        [FromBody] CancelWorkOrderRequest request,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.CancelAsync(id, request, cancellationToken));

    /// <summary>
    /// Registra un repuesto en la orden. La existencia se valida y descuenta al
    /// completar la orden, no al agregar la línea.
    /// </summary>
    [HttpPost("{id:guid}/parts")]
    [HasPermission(Permissions.WorkOrders.Parts)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<WorkOrderDto>> AddPart(
        Guid id,
        [FromBody] AddWorkOrderPartRequest request,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.AddPartAsync(id, request, cancellationToken));

    /// <summary>Quita un repuesto de una orden que aún no ha sido completada.</summary>
    [HttpDelete("{id:guid}/parts/{partId:guid}")]
    [HasPermission(Permissions.WorkOrders.Parts)]
    [ProducesResponseType<WorkOrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WorkOrderDto>> RemovePart(
        Guid id,
        Guid partId,
        CancellationToken cancellationToken) =>
        Ok(await workOrderService.RemovePartAsync(id, partId, cancellationToken));
}
