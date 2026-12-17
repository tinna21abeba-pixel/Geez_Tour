using FluentValidation;
using GeezTour.Api.DTOs.Restaurants;
using GeezTour.Api.Models;

namespace GeezTour.Api.Validation;

public class CreateRestaurantRequestValidator : AbstractValidator<CreateRestaurantRequest>
{
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public CreateRestaurantRequestValidator()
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

        RuleFor(x => x.DestinationId)
            .NotEmpty();

        RuleFor(x => x.Address)
            .MaximumLength(300);

        RuleFor(x => x.Latitude)
            .InclusiveBetween(-90, 90);

        RuleFor(x => x.Longitude)
            .InclusiveBetween(-180, 180);

        RuleFor(x => x.Phone)
            .MaximumLength(50);

        RuleFor(x => x.PriceLevel)
            .InclusiveBetween((short)1, (short)4);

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

public class UpdateRestaurantRequestValidator : AbstractValidator<UpdateRestaurantRequest>
{
    public UpdateRestaurantRequestValidator()
    {
        Include(new CreateRestaurantRequestValidator());
    }
}

public class UpdateRestaurantStatusRequestValidator : AbstractValidator<UpdateRestaurantStatusRequest>
{
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public UpdateRestaurantStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
    }
}
