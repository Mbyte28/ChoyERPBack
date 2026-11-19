using ChoyERP.Application.Features.Maintenance.Dtos;
using ChoyERP.Domain.Entities.Maintenance;
using FluentValidation;

namespace ChoyERP.Application.Features.Maintenance.Validators;

public sealed class CreateTechnicalVisitRequestValidator
    : AbstractValidator<CreateTechnicalVisitRequest>
{
    public CreateTechnicalVisitRequestValidator()
    {
        RuleFor(x => x.InstallationId).NotEmpty();
        RuleFor(x => x.Purpose).IsInEnum();
        RuleFor(x => x.ResponsibleWorkerId).NotEmpty();

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("El motivo de la visita es obligatorio.")
            .MaximumLength(1000);

        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class UpdateTechnicalVisitRequestValidator
    : AbstractValidator<UpdateTechnicalVisitRequest>
{
    public UpdateTechnicalVisitRequestValidator()
    {
        RuleFor(x => x.Purpose).IsInEnum();
        RuleFor(x => x.ResponsibleWorkerId).NotEmpty();

        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("El motivo de la visita es obligatorio.")
            .MaximumLength(1000);

        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class CompleteTechnicalVisitRequestValidator
    : AbstractValidator<CompleteTechnicalVisitRequest>
{
    public CompleteTechnicalVisitRequestValidator()
    {
        RuleFor(x => x.Result)
            .NotEmpty().WithMessage("El resultado de la visita es obligatorio.")
            .MaximumLength(5000);
    }
}

public sealed class CancelTechnicalVisitRequestValidator
    : AbstractValidator<CancelTechnicalVisitRequest>
{
    public CancelTechnicalVisitRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("El motivo de anulación es obligatorio.")
            .MaximumLength(500);
    }
}

public sealed class RecordInspectionRequestValidator : AbstractValidator<RecordInspectionRequest>
{
    public RecordInspectionRequestValidator()
    {
        RuleFor(x => x.EquipmentId).NotEmpty();
        RuleFor(x => x.Result).IsInEnum();
        RuleFor(x => x.Observations).MaximumLength(2000);

        RuleForEach(x => x.Measurements).ChildRules(measurement =>
        {
            measurement.RuleFor(m => m.Name)
                .NotEmpty().WithMessage("El nombre de la medición es obligatorio.")
                .MaximumLength(100);

            measurement.RuleFor(m => m.Unit).MaximumLength(30);
            measurement.RuleFor(m => m.Notes).MaximumLength(500);
        });
    }
}

public sealed class CreateMaintenancePlanRequestValidator
    : AbstractValidator<CreateMaintenancePlanRequest>
{
    public CreateMaintenancePlanRequestValidator()
    {
        RuleFor(x => x.InstallationId).NotEmpty();
        RuleFor(x => x.ResponsibleWorkerId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del plan es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Frequency).IsInEnum();

        RuleFor(x => x.IntervalDays)
            .NotNull().When(x => x.Frequency == MaintenanceFrequency.Custom)
            .GreaterThan(0).When(x => x.Frequency == MaintenanceFrequency.Custom)
            .WithMessage("El intervalo en días es obligatorio y debe ser mayor que cero.");

        RuleFor(x => x.IntervalDays)
            .Null().When(x => x.Frequency != MaintenanceFrequency.Custom);

        RuleFor(x => x.EndDate)
            .Must((request, endDate) => endDate is null || endDate >= request.StartDate)
            .WithMessage("El fin de vigencia no puede ser anterior a la fecha de inicio.");

        RuleFor(x => x.NextDueDate)
            .Must((request, nextDueDate) => nextDueDate is null || nextDueDate >= request.StartDate)
            .WithMessage("La próxima fecha no puede ser anterior a la fecha de inicio.");
    }
}

public sealed class UpdateMaintenancePlanRequestValidator
    : AbstractValidator<UpdateMaintenancePlanRequest>
{
    public UpdateMaintenancePlanRequestValidator()
    {
        RuleFor(x => x.ResponsibleWorkerId).NotEmpty();

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del plan es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.Frequency).IsInEnum();

        RuleFor(x => x.IntervalDays)
            .NotNull().When(x => x.Frequency == MaintenanceFrequency.Custom)
            .GreaterThan(0).When(x => x.Frequency == MaintenanceFrequency.Custom)
            .WithMessage("El intervalo en días es obligatorio y debe ser mayor que cero.");

        RuleFor(x => x.IntervalDays)
            .Null().When(x => x.Frequency != MaintenanceFrequency.Custom);

        RuleFor(x => x.EndDate)
            .Must((request, endDate) => endDate is null || endDate >= request.StartDate)
            .WithMessage("El fin de vigencia no puede ser anterior a la fecha de inicio.");

        RuleFor(x => x.NextDueDate)
            .Must((request, nextDueDate) => nextDueDate is null || nextDueDate >= request.StartDate)
            .WithMessage("La próxima fecha no puede ser anterior a la fecha de inicio.");
    }
}

public sealed class CreateWorkOrderRequestValidator : AbstractValidator<CreateWorkOrderRequest>
{
    public CreateWorkOrderRequestValidator()
    {
        RuleFor(x => x.InstallationId)
            .NotNull().When(x => x.MaintenancePlanId is null)
            .WithMessage("La instalación es obligatoria cuando la orden no proviene de un plan.");

        RuleFor(x => x.AssignedWorkerId)
            .NotNull().When(x => x.MaintenancePlanId is null)
            .WithMessage("El trabajador responsable es obligatorio cuando la orden no proviene de un plan.");

        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Priority).IsInEnum();

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título de la orden es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class CreatePlanWorkOrderRequestValidator
    : AbstractValidator<CreatePlanWorkOrderRequest>
{
    public CreatePlanWorkOrderRequestValidator()
    {
        RuleFor(x => x.Priority).IsInEnum().When(x => x.Priority is not null);
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
    }
}

public sealed class UpdateWorkOrderRequestValidator : AbstractValidator<UpdateWorkOrderRequest>
{
    public UpdateWorkOrderRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título de la orden es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.AssignedWorkerId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class ScheduleWorkOrderRequestValidator : AbstractValidator<ScheduleWorkOrderRequest>
{
    public ScheduleWorkOrderRequestValidator()
    {
    }
}

public sealed class StartWorkOrderRequestValidator : AbstractValidator<StartWorkOrderRequest>
{
    public StartWorkOrderRequestValidator()
    {
    }
}

public sealed class CompleteWorkOrderRequestValidator : AbstractValidator<CompleteWorkOrderRequest>
{
    public CompleteWorkOrderRequestValidator()
    {
        RuleFor(x => x.Diagnosis)
            .NotEmpty().WithMessage("El diagnóstico es obligatorio al completar la orden.")
            .MaximumLength(4000);

        RuleFor(x => x.Solution).MaximumLength(4000);

        RuleFor(x => x.Activities)
            .NotEmpty().WithMessage("Las actividades ejecutadas son obligatorias.")
            .MaximumLength(8000);

        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class CancelWorkOrderRequestValidator : AbstractValidator<CancelWorkOrderRequest>
{
    public CancelWorkOrderRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("El motivo de anulación es obligatorio.")
            .MaximumLength(500);
    }
}

public sealed class AddWorkOrderPartRequestValidator : AbstractValidator<AddWorkOrderPartRequest>
{
    public AddWorkOrderPartRequestValidator()
    {
        RuleFor(x => x.InventoryItemId).NotEmpty();

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("La cantidad del repuesto debe ser mayor que cero.");

        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
