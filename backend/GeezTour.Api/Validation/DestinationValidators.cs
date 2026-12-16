using FluentValidation;
using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.Models;

namespace GeezTour.Api.Validation;

public class CreateDestinationRequestValidator : AbstractValidator<CreateDestinationRequest>
{
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public CreateDestinationRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Slug)
            .MaximumLength(150)
            .Matches("^[a-z0-9-]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.Slug))
            .WithMessage("Slug may only contain lowercase letters, numbers, and hyphens.");

        RuleFor(x => x.Summary)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(x => x.Description)
            .NotEmpty();

        RuleFor(x => x.RegionId)
            .NotEmpty();

        RuleFor(x => x.CategoryId)
            .NotEmpty();

        RuleFor(x => x.City)
            .MaximumLength(150);

        RuleFor(x => x.Address)
            .MaximumLength(300);

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90);

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180);

        RuleFor(x => x.BestTimeToVisit)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.VisitDurationHours)
            .GreaterThan(0)
            .When(x => x.VisitDurationHours.HasValue);

        RuleFor(x => x.CoverImageUrl)
            .MaximumLength(500)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.CoverImageUrl))
            .WithMessage("CoverImageUrl must be a valid absolute URL.");

        RuleFor(x => x.CoverImageAlt)
            .MaximumLength(250);

        RuleFor(x => x.Status)
            .Must(status => AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
    }
}

public class UpdateDestinationRequestValidator : AbstractValidator<UpdateDestinationRequest>
{
    public UpdateDestinationRequestValidator()
    {
        Include(new CreateDestinationRequestValidator());
    }
}

public class UpdateDestinationStatusRequestValidator : AbstractValidator<UpdateDestinationStatusRequest>
{
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public UpdateDestinationStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
    }
}
