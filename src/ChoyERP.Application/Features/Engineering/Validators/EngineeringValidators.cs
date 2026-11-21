using ChoyERP.Application.Features.Engineering.Dtos;
using ChoyERP.Domain.Entities.Engineering;
using FluentValidation;

namespace ChoyERP.Application.Features.Engineering.Validators;

public sealed class CreateRefrigerationSystemRequestValidator
    : AbstractValidator<CreateRefrigerationSystemRequest>
{
    public CreateRefrigerationSystemRequestValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del sistema es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Location).MaximumLength(300);
        RuleFor(x => x.RefrigerantType).MaximumLength(100);
        RuleFor(x => x.Specifications).MaximumLength(4000);
        RuleFor(x => x.Notes).MaximumLength(2000);

        RuleFor(x => x.OperatingTemperatureMaxC)
            .Must((request, max) =>
                request.OperatingTemperatureMinC is null
                || max is null
                || max >= request.OperatingTemperatureMinC)
            .WithMessage("La temperatura máxima no puede ser menor que la mínima.");

        RuleFor(x => x.CapacityKw)
            .GreaterThan(0).When(x => x.CapacityKw is not null)
            .WithMessage("La capacidad debe ser mayor que cero.");
    }
}

public sealed class UpdateRefrigerationSystemRequestValidator
    : AbstractValidator<UpdateRefrigerationSystemRequest>
{
    public UpdateRefrigerationSystemRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del sistema es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Location).MaximumLength(300);
        RuleFor(x => x.RefrigerantType).MaximumLength(100);
        RuleFor(x => x.Specifications).MaximumLength(4000);
        RuleFor(x => x.Notes).MaximumLength(2000);

        RuleFor(x => x.OperatingTemperatureMaxC)
            .Must((request, max) =>
                request.OperatingTemperatureMinC is null
                || max is null
                || max >= request.OperatingTemperatureMinC)
            .WithMessage("La temperatura máxima no puede ser menor que la mínima.");

        RuleFor(x => x.CapacityKw)
            .GreaterThan(0).When(x => x.CapacityKw is not null)
            .WithMessage("La capacidad debe ser mayor que cero.");
    }
}

public sealed class SetRefrigerationSystemStatusRequestValidator
    : AbstractValidator<SetRefrigerationSystemStatusRequest>
{
    public SetRefrigerationSystemStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public sealed class CreateSystemComponentRequestValidator
    : AbstractValidator<CreateSystemComponentRequest>
{
    public CreateSystemComponentRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del componente es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Brand).MaximumLength(100);
        RuleFor(x => x.Model).MaximumLength(100);
        RuleFor(x => x.SerialNumber).MaximumLength(100);
        RuleFor(x => x.Unit).MaximumLength(30);
        RuleFor(x => x.Capacity).MaximumLength(100);
        RuleFor(x => x.Specifications).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(1000);

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("La cantidad del componente debe ser mayor que cero.");
    }
}

public sealed class UpdateSystemComponentRequestValidator
    : AbstractValidator<UpdateSystemComponentRequest>
{
    public UpdateSystemComponentRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del componente es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Brand).MaximumLength(100);
        RuleFor(x => x.Model).MaximumLength(100);
        RuleFor(x => x.SerialNumber).MaximumLength(100);
        RuleFor(x => x.Unit).MaximumLength(30);
        RuleFor(x => x.Capacity).MaximumLength(100);
        RuleFor(x => x.Specifications).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(1000);

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("La cantidad del componente debe ser mayor que cero.");
    }
}

public sealed class CreateTechnicalDocumentRequestValidator
    : AbstractValidator<CreateTechnicalDocumentRequest>
{
    public CreateTechnicalDocumentRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título del documento es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(2000);

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("El nombre del archivo es obligatorio.")
            .MaximumLength(300);

        RuleFor(x => x.FileUrl)
            .NotEmpty().WithMessage("La ubicación del archivo es obligatoria.")
            .MaximumLength(1000);

        RuleFor(x => x.ContentType).MaximumLength(150);

        RuleFor(x => x.FileSizeBytes)
            .GreaterThanOrEqualTo(0).When(x => x.FileSizeBytes is not null)
            .WithMessage("El tamaño del archivo no puede ser negativo.");

        RuleFor(x => x.Version)
            .GreaterThan(0).When(x => x.Version is not null)
            .WithMessage("La versión del documento debe ser mayor que cero.");

        RuleFor(x => x)
            .Must(x => x.ProjectId is not null || x.InstallationId is not null || x.SystemId is not null)
            .WithName("Target")
            .WithMessage(
                "El documento debe asociarse al menos a un proyecto, "
                + "una instalación o un sistema.");
    }
}

public sealed class UpdateTechnicalDocumentRequestValidator
    : AbstractValidator<UpdateTechnicalDocumentRequest>
{
    public UpdateTechnicalDocumentRequestValidator()
    {
        RuleFor(x => x.Type).IsInEnum();

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título del documento es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Notes).MaximumLength(2000);

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("El nombre del archivo es obligatorio.")
            .MaximumLength(300);

        RuleFor(x => x.FileUrl)
            .NotEmpty().WithMessage("La ubicación del archivo es obligatoria.")
            .MaximumLength(1000);

        RuleFor(x => x.ContentType).MaximumLength(150);

        RuleFor(x => x.FileSizeBytes)
            .GreaterThanOrEqualTo(0).When(x => x.FileSizeBytes is not null)
            .WithMessage("El tamaño del archivo no puede ser negativo.");

        RuleFor(x => x.Version)
            .GreaterThan(0).When(x => x.Version is not null)
            .WithMessage("La versión del documento debe ser mayor que cero.");

        RuleFor(x => x)
            .Must(x => x.ProjectId is not null || x.InstallationId is not null || x.SystemId is not null)
            .WithName("Target")
            .WithMessage(
                "El documento debe asociarse al menos a un proyecto, "
                + "una instalación o un sistema.");
    }
}

public sealed class SetTechnicalDocumentStatusRequestValidator
    : AbstractValidator<SetTechnicalDocumentStatusRequest>
{
    public SetTechnicalDocumentStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .Must(status => status is TechnicalDocumentStatus.Approved or TechnicalDocumentStatus.Obsolete)
            .WithMessage("El documento solo se puede aprobar o marcar como obsoleto.");

        RuleFor(x => x.ApprovedByWorkerId)
            .NotNull().When(x => x.Status == TechnicalDocumentStatus.Approved)
            .WithMessage("El trabajador que aprueba el documento es obligatorio.");

        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
