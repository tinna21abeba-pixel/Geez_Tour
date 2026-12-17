using FluentValidation;
using GeezTour.Api.DTOs.Trips;
using GeezTour.Api.Models;

namespace GeezTour.Api.Validation;

public class CreateTripRequestValidator : AbstractValidator<CreateTripRequest>
{
    public CreateTripRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate!.Value)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithMessage("End date must be on or after the start date.");

        RuleFor(x => x.Notes)
            .MaximumLength(2000);

        RuleFor(x => x.InitialDays)
            .InclusiveBetween(1, 30)
            .When(x => x.InitialDays.HasValue)
            .WithMessage("Initial days must be between 1 and 30.");
    }
}

public class UpdateTripRequestValidator : AbstractValidator<UpdateTripRequest>
{
    public UpdateTripRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate!.Value)
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue)
            .WithMessage("End date must be on or after the start date.");

        RuleFor(x => x.Notes)
            .MaximumLength(2000);
    }
}

public class CreateTripDayRequestValidator : AbstractValidator<CreateTripDayRequest>
{
    public CreateTripDayRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(200);

        RuleFor(x => x.DayNumber)
            .InclusiveBetween(1, 60)
            .When(x => x.DayNumber.HasValue);
    }
}

public class UpdateTripDayRequestValidator : AbstractValidator<UpdateTripDayRequest>
{
    public UpdateTripDayRequestValidator()
    {
        RuleFor(x => x.Title)
            .MaximumLength(200);
    }
}

public class CreateTripItemRequestValidator : AbstractValidator<CreateTripItemRequest>
{
    private static readonly string[] AllowedTypes = Enum.GetNames<FavoriteTargetType>();

    public CreateTripItemRequestValidator()
    {
        RuleFor(x => x.TargetType)
            .NotEmpty()
            .Must(t => AllowedTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
            .WithMessage("TargetType must be Destination, Accommodation, Restaurant, or Food.");

        RuleFor(x => x.TargetId)
            .NotEmpty();

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0)
            .When(x => x.SortOrder.HasValue);

        RuleFor(x => x.StartTime)
            .MaximumLength(16);

        RuleFor(x => x.Notes)
            .MaximumLength(1000);
    }
}

public class UpdateTripItemRequestValidator : AbstractValidator<UpdateTripItemRequest>
{
    public UpdateTripItemRequestValidator()
    {
        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0)
            .When(x => x.SortOrder.HasValue);

        RuleFor(x => x.StartTime)
            .MaximumLength(16);

        RuleFor(x => x.Notes)
            .MaximumLength(1000);
    }
}

public class ReorderTripItemsRequestValidator : AbstractValidator<ReorderTripItemsRequest>
{
    public ReorderTripItemsRequestValidator()
    {
        RuleFor(x => x.ItemIds)
            .NotNull()
            .Must(ids => ids.Count > 0)
            .WithMessage("ItemIds must contain at least one item.");
    }
}
