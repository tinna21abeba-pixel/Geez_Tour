using FluentValidation;
using GeezTour.Api.DTOs.Foods;
using GeezTour.Api.Models;

namespace GeezTour.Api.Validation;

public class CreateFoodRequestValidator : AbstractValidator<CreateFoodRequest>
{
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public CreateFoodRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Slug)
            .MaximumLength(150)
            .Matches("^[a-z0-9-]+$")
            .When(x => !string.IsNullOrWhiteSpace(x.Slug))
            .WithMessage("Slug may only contain lowercase letters, numbers, and hyphens.");

        RuleFor(x => x.Description)
            .NotEmpty();

        RuleFor(x => x.CulturalBackground)
            .NotEmpty();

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

public class UpdateFoodRequestValidator : AbstractValidator<UpdateFoodRequest>
{
    public UpdateFoodRequestValidator()
    {
        Include(new CreateFoodRequestValidator());
    }
}

public class UpdateFoodStatusRequestValidator : AbstractValidator<UpdateFoodStatusRequest>
{
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public UpdateFoodStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
    }
}
