using FluentValidation;
using GeezTour.Api.DTOs.Accommodations;
using GeezTour.Api.Models;

namespace GeezTour.Api.Validation;

public class CreateAccommodationRequestValidator : AbstractValidator<CreateAccommodationRequest>
{
    private static readonly string[] AllowedTypes = Enum.GetNames<AccommodationType>();
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public CreateAccommodationRequestValidator()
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

        RuleFor(x => x.Type)
            .NotEmpty()
            .Must(type => AllowedTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Type must be one of: {string.Join(", ", AllowedTypes)}.");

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

        RuleFor(x => x.Email)
            .EmailAddress()
            .MaximumLength(200)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Website)
            .MaximumLength(300)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Website))
            .WithMessage("Website must be a valid absolute URL.");

        RuleFor(x => x.PriceMin)
            .GreaterThanOrEqualTo(0);

        RuleFor(x => x.PriceMax)
            .GreaterThanOrEqualTo(x => x.PriceMin);

        RuleFor(x => x.Currency)
            .NotEmpty()
            .Length(3);

        RuleFor(x => x.StarRating)
            .InclusiveBetween((short)1, (short)5)
            .When(x => x.StarRating.HasValue);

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

public class UpdateAccommodationRequestValidator : AbstractValidator<UpdateAccommodationRequest>
{
    public UpdateAccommodationRequestValidator()
    {
        Include(new CreateAccommodationRequestValidator());
    }
}

public class UpdateAccommodationStatusRequestValidator : AbstractValidator<UpdateAccommodationStatusRequest>
{
    private static readonly string[] AllowedStatuses = Enum.GetNames<DestinationStatus>();

    public UpdateAccommodationStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(status => AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Status must be one of: {string.Join(", ", AllowedStatuses)}.");
    }
}
