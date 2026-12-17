using System.Security.Cryptography;
using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Trips;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Services;

public class TripService : ITripService
{
    private readonly AppDbContext _dbContext;

    public TripService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<IReadOnlyList<TripSummaryDto>>> GetMyTripsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var trips = await _dbContext.Trips
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .Select(t => new TripSummaryDto(
                t.Id,
                t.Title,
                t.StartDate,
                t.EndDate,
                t.Notes,
                t.IsPublic,
                t.ShareToken,
                t.Days.Count,
                t.Days.SelectMany(d => d.Items).Count(),
                t.CreatedAt,
                t.UpdatedAt))
            .OrderByDescending(t => t.UpdatedAt)
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<TripSummaryDto>>.Success(StatusCodes.Status200OK, trips);
    }

    public async Task<ServiceResult<TripDetailDto>> GetTripByIdAsync(
        Guid userId,
        Guid tripId,
        CancellationToken cancellationToken)
    {
        var trip = await LoadTripGraphAsync(tripId, cancellationToken);
        if (trip is null)
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status404NotFound, "Trip not found.");
        }

        if (trip.UserId != userId)
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        var dto = await MapTripDetailAsync(trip, cancellationToken);
        return ServiceResult<TripDetailDto>.Success(StatusCodes.Status200OK, dto);
    }

    public async Task<ServiceResult<TripDetailDto>> GetSharedTripAsync(
        string token,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status404NotFound, "Shared trip not found.");
        }

        var normalized = token.Trim();
        var trip = await _dbContext.Trips
            .AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.Days.OrderBy(d => d.DayNumber))
                .ThenInclude(d => d.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt))
            .FirstOrDefaultAsync(t => t.IsPublic && t.ShareToken == normalized, cancellationToken);

        if (trip is null)
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status404NotFound, "Shared trip not found.");
        }

        var dto = await MapTripDetailAsync(trip, cancellationToken);
        return ServiceResult<TripDetailDto>.Success(StatusCodes.Status200OK, dto);
    }

    public async Task<ServiceResult<TripDetailDto>> CreateTripAsync(
        Guid userId,
        CreateTripRequest request,
        CancellationToken cancellationToken)
    {
        var dayCount = 1;
        if (request.InitialDays.HasValue)
        {
            dayCount = request.InitialDays.Value;
        }
        else if (request.StartDate.HasValue && request.EndDate.HasValue)
        {
            dayCount = Math.Clamp(request.EndDate.Value.DayNumber - request.StartDate.Value.DayNumber + 1, 1, 30);
        }

        var trip = new Trip
        {
            UserId = userId,
            Title = request.Title.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        for (var i = 1; i <= dayCount; i++)
        {
            trip.Days.Add(new TripDay
            {
                TripId = trip.Id,
                DayNumber = i,
                Title = $"Day {i}"
            });
        }

        _dbContext.Trips.Add(trip);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadTripGraphAsync(trip.Id, cancellationToken);
        var dto = await MapTripDetailAsync(loaded!, cancellationToken);
        return ServiceResult<TripDetailDto>.Success(StatusCodes.Status201Created, dto);
    }

    public async Task<ServiceResult<TripDetailDto>> UpdateTripAsync(
        Guid userId,
        Guid tripId,
        UpdateTripRequest request,
        CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips.FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);
        if (trip is null)
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status404NotFound, "Trip not found.");
        }

        if (trip.UserId != userId)
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        trip.Title = request.Title.Trim();
        trip.StartDate = request.StartDate;
        trip.EndDate = request.EndDate;
        trip.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        trip.IsPublic = request.IsPublic;
        if (trip.IsPublic && string.IsNullOrWhiteSpace(trip.ShareToken))
        {
            trip.ShareToken = GenerateShareToken();
        }
        trip.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadTripGraphAsync(trip.Id, cancellationToken);
        var dto = await MapTripDetailAsync(loaded!, cancellationToken);
        return ServiceResult<TripDetailDto>.Success(StatusCodes.Status200OK, dto);
    }

    public async Task<ServiceResult<TripDetailDto>> UpdateShareAsync(
        Guid userId,
        Guid tripId,
        UpdateTripShareRequest request,
        CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips.FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);
        if (trip is null)
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status404NotFound, "Trip not found.");
        }

        if (trip.UserId != userId)
        {
            return ServiceResult<TripDetailDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        trip.IsPublic = request.IsPublic;
        if (request.IsPublic && (request.RegenerateToken || string.IsNullOrWhiteSpace(trip.ShareToken)))
        {
            trip.ShareToken = GenerateShareToken();
        }
        trip.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadTripGraphAsync(trip.Id, cancellationToken);
        var dto = await MapTripDetailAsync(loaded!, cancellationToken);
        return ServiceResult<TripDetailDto>.Success(StatusCodes.Status200OK, dto);
    }

    public async Task<ServiceResult<bool>> DeleteTripAsync(
        Guid userId,
        Guid tripId,
        CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips.FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);
        if (trip is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Trip not found.");
        }

        if (trip.UserId != userId)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        trip.IsDeleted = true;
        trip.IsPublic = false;
        trip.ShareToken = null;
        trip.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    public async Task<ServiceResult<TripDayDto>> AddDayAsync(
        Guid userId,
        Guid tripId,
        CreateTripDayRequest request,
        CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Days)
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);

        if (trip is null)
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status404NotFound, "Trip not found.");
        }

        if (trip.UserId != userId)
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        var nextNumber = trip.Days.Count > 0 ? trip.Days.Max(d => d.DayNumber) + 1 : 1;
        var dayNumber = request.DayNumber ?? nextNumber;

        if (trip.Days.Any(d => d.DayNumber == dayNumber))
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status400BadRequest, $"Day {dayNumber} already exists in this trip.");
        }

        var day = new TripDay
        {
            TripId = trip.Id,
            DayNumber = dayNumber,
            Title = string.IsNullOrWhiteSpace(request.Title) ? $"Day {dayNumber}" : request.Title.Trim()
        };

        _dbContext.TripDays.Add(day);
        trip.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var dto = new TripDayDto(day.Id, day.DayNumber, day.Title, Array.Empty<TripItemDto>());
        return ServiceResult<TripDayDto>.Success(StatusCodes.Status201Created, dto);
    }

    public async Task<ServiceResult<TripDayDto>> UpdateDayAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        UpdateTripDayRequest request,
        CancellationToken cancellationToken)
    {
        var day = await _dbContext.TripDays
            .Include(d => d.Trip)
            .FirstOrDefaultAsync(d => d.Id == dayId && d.TripId == tripId, cancellationToken);

        if (day is null)
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status404NotFound, "Trip day not found.");
        }

        if (day.Trip.UserId != userId)
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        day.Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();
        day.UpdatedAt = DateTime.UtcNow;
        day.Trip.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadTripGraphAsync(tripId, cancellationToken);
        var mapped = await MapTripDetailAsync(loaded!, cancellationToken);
        var dayDto = mapped.Days.First(d => d.Id == dayId);
        return ServiceResult<TripDayDto>.Success(StatusCodes.Status200OK, dayDto);
    }

    public async Task<ServiceResult<bool>> DeleteDayAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips
            .Include(t => t.Days.OrderBy(d => d.DayNumber))
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);

        if (trip is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Trip not found.");
        }

        if (trip.UserId != userId)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        var day = trip.Days.FirstOrDefault(d => d.Id == dayId);
        if (day is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Trip day not found.");
        }

        _dbContext.TripDays.Remove(day);
        var remaining = trip.Days.Where(d => d.Id != dayId).OrderBy(d => d.DayNumber).ToList();
        for (var i = 0; i < remaining.Count; i++)
        {
            remaining[i].DayNumber = i + 1;
            remaining[i].UpdatedAt = DateTime.UtcNow;
        }
        trip.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    public async Task<ServiceResult<TripItemDto>> AddItemAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        CreateTripItemRequest request,
        CancellationToken cancellationToken)
    {
        var day = await _dbContext.TripDays
            .Include(d => d.Trip)
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.Id == dayId && d.TripId == tripId, cancellationToken);

        if (day is null)
        {
            return ServiceResult<TripItemDto>.Failure(StatusCodes.Status404NotFound, "Trip day not found.");
        }

        if (day.Trip.UserId != userId)
        {
            return ServiceResult<TripItemDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        if (!TryParseTargetType(request.TargetType, out var targetType))
        {
            return ServiceResult<TripItemDto>.Failure(
                StatusCodes.Status400BadRequest,
                "TargetType must be Destination, Accommodation, Restaurant, or Food.");
        }

        if (!await TargetExistsAsync(targetType, request.TargetId, cancellationToken))
        {
            return ServiceResult<TripItemDto>.Failure(StatusCodes.Status404NotFound, $"{targetType} not found.");
        }

        var nextSortOrder = day.Items.Count > 0 ? day.Items.Max(i => i.SortOrder) + 1 : 0;
        var item = new TripItem
        {
            TripDayId = day.Id,
            TargetType = targetType,
            TargetId = request.TargetId,
            SortOrder = request.SortOrder ?? nextSortOrder,
            StartTime = string.IsNullOrWhiteSpace(request.StartTime) ? null : request.StartTime.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        _dbContext.TripItems.Add(item);
        day.UpdatedAt = DateTime.UtcNow;
        day.Trip.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadTripGraphAsync(tripId, cancellationToken);
        var mapped = await MapTripDetailAsync(loaded!, cancellationToken);
        var itemDto = mapped.Days.SelectMany(d => d.Items).First(i => i.Id == item.Id);
        return ServiceResult<TripItemDto>.Success(StatusCodes.Status201Created, itemDto);
    }

    public async Task<ServiceResult<TripItemDto>> UpdateItemAsync(
        Guid userId,
        Guid tripId,
        Guid itemId,
        UpdateTripItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = await _dbContext.TripItems
            .Include(i => i.TripDay)
                .ThenInclude(d => d.Trip)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.TripDay.TripId == tripId, cancellationToken);

        if (item is null)
        {
            return ServiceResult<TripItemDto>.Failure(StatusCodes.Status404NotFound, "Trip item not found.");
        }

        if (item.TripDay.Trip.UserId != userId)
        {
            return ServiceResult<TripItemDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        if (request.TripDayId.HasValue && request.TripDayId.Value != item.TripDayId)
        {
            var destinationDay = await _dbContext.TripDays
                .Include(d => d.Items)
                .FirstOrDefaultAsync(d => d.Id == request.TripDayId.Value && d.TripId == tripId, cancellationToken);

            if (destinationDay is null)
            {
                return ServiceResult<TripItemDto>.Failure(StatusCodes.Status400BadRequest, "Target day does not belong to this trip.");
            }

            item.TripDayId = destinationDay.Id;
            if (!request.SortOrder.HasValue)
            {
                item.SortOrder = destinationDay.Items.Count > 0 ? destinationDay.Items.Max(i => i.SortOrder) + 1 : 0;
            }
        }

        if (request.SortOrder.HasValue)
        {
            item.SortOrder = request.SortOrder.Value;
        }

        item.StartTime = string.IsNullOrWhiteSpace(request.StartTime) ? null : request.StartTime.Trim();
        item.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        item.UpdatedAt = DateTime.UtcNow;
        item.TripDay.Trip.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadTripGraphAsync(tripId, cancellationToken);
        var mapped = await MapTripDetailAsync(loaded!, cancellationToken);
        var itemDto = mapped.Days.SelectMany(d => d.Items).First(i => i.Id == item.Id);
        return ServiceResult<TripItemDto>.Success(StatusCodes.Status200OK, itemDto);
    }

    public async Task<ServiceResult<TripDayDto>> ReorderDayItemsAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        ReorderTripItemsRequest request,
        CancellationToken cancellationToken)
    {
        var day = await _dbContext.TripDays
            .Include(d => d.Trip)
            .Include(d => d.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt))
            .FirstOrDefaultAsync(d => d.Id == dayId && d.TripId == tripId, cancellationToken);

        if (day is null)
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status404NotFound, "Trip day not found.");
        }

        if (day.Trip.UserId != userId)
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        var distinctIds = request.ItemIds.Distinct().ToList();
        if (distinctIds.Count != request.ItemIds.Count)
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status400BadRequest, "Duplicate item IDs are not allowed.");
        }

        var itemMap = day.Items.ToDictionary(i => i.Id);
        if (distinctIds.Any(id => !itemMap.ContainsKey(id)))
        {
            return ServiceResult<TripDayDto>.Failure(StatusCodes.Status400BadRequest, "All item IDs must belong to the specified day.");
        }

        var orderIndex = 0;
        var seen = new HashSet<Guid>();
        foreach (var id in distinctIds)
        {
            var entry = itemMap[id];
            entry.SortOrder = orderIndex++;
            entry.UpdatedAt = DateTime.UtcNow;
            seen.Add(id);
        }

        foreach (var leftover in day.Items.Where(i => !seen.Contains(i.Id)))
        {
            leftover.SortOrder = orderIndex++;
            leftover.UpdatedAt = DateTime.UtcNow;
        }

        day.UpdatedAt = DateTime.UtcNow;
        day.Trip.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var loaded = await LoadTripGraphAsync(tripId, cancellationToken);
        var mapped = await MapTripDetailAsync(loaded!, cancellationToken);
        var dayDto = mapped.Days.First(d => d.Id == dayId);
        return ServiceResult<TripDayDto>.Success(StatusCodes.Status200OK, dayDto);
    }

    public async Task<ServiceResult<bool>> DeleteItemAsync(
        Guid userId,
        Guid tripId,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var item = await _dbContext.TripItems
            .Include(i => i.TripDay)
                .ThenInclude(d => d.Trip)
            .Include(i => i.TripDay)
                .ThenInclude(d => d.Items)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.TripDay.TripId == tripId, cancellationToken);

        if (item is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Trip item not found.");
        }

        if (item.TripDay.Trip.UserId != userId)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status403Forbidden, "You do not have access to this trip.");
        }

        var day = item.TripDay;
        _dbContext.TripItems.Remove(item);
        var remaining = day.Items
            .Where(i => i.Id != itemId)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.CreatedAt)
            .ToList();

        for (var i = 0; i < remaining.Count; i++)
        {
            remaining[i].SortOrder = i;
            remaining[i].UpdatedAt = DateTime.UtcNow;
        }

        day.UpdatedAt = DateTime.UtcNow;
        day.Trip.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    private Task<Trip?> LoadTripGraphAsync(Guid tripId, CancellationToken cancellationToken)
    {
        return _dbContext.Trips
            .AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.Days.OrderBy(d => d.DayNumber))
                .ThenInclude(d => d.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt))
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);
    }

    private async Task<TripDetailDto> MapTripDetailAsync(Trip trip, CancellationToken cancellationToken)
    {
        var allItems = trip.Days.SelectMany(d => d.Items).ToList();

        var destinationIds = allItems.Where(i => i.TargetType == FavoriteTargetType.Destination).Select(i => i.TargetId).Distinct().ToList();
        var accommodationIds = allItems.Where(i => i.TargetType == FavoriteTargetType.Accommodation).Select(i => i.TargetId).Distinct().ToList();
        var restaurantIds = allItems.Where(i => i.TargetType == FavoriteTargetType.Restaurant).Select(i => i.TargetId).Distinct().ToList();
        var foodIds = allItems.Where(i => i.TargetType == FavoriteTargetType.Food).Select(i => i.TargetId).Distinct().ToList();

        var destinations = destinationIds.Count == 0
            ? new Dictionary<Guid, Destination>()
            : await _dbContext.Destinations
                .AsNoTracking()
                .Include(d => d.Region)
                .Include(d => d.Category)
                .Where(d => destinationIds.Contains(d.Id) && d.Status == DestinationStatus.Published)
                .ToDictionaryAsync(d => d.Id, cancellationToken);

        var accommodations = accommodationIds.Count == 0
            ? new Dictionary<Guid, Accommodation>()
            : await _dbContext.Accommodations
                .AsNoTracking()
                .Include(a => a.Destination)
                .Where(a => accommodationIds.Contains(a.Id) && a.Status == DestinationStatus.Published)
                .ToDictionaryAsync(a => a.Id, cancellationToken);

        var restaurants = restaurantIds.Count == 0
            ? new Dictionary<Guid, Restaurant>()
            : await _dbContext.Restaurants
                .AsNoTracking()
                .Include(r => r.Destination)
                .Where(r => restaurantIds.Contains(r.Id) && r.Status == DestinationStatus.Published)
                .ToDictionaryAsync(r => r.Id, cancellationToken);

        var foods = foodIds.Count == 0
            ? new Dictionary<Guid, Food>()
            : await _dbContext.Foods
                .AsNoTracking()
                .Where(f => foodIds.Contains(f.Id) && f.Status == DestinationStatus.Published)
                .ToDictionaryAsync(f => f.Id, cancellationToken);

        var destCovers = await GetCoverMapAsync(MediaOwnerType.Destination, destinationIds, cancellationToken);
        var accCovers = await GetCoverMapAsync(MediaOwnerType.Accommodation, accommodationIds, cancellationToken);
        var restCovers = await GetCoverMapAsync(MediaOwnerType.Restaurant, restaurantIds, cancellationToken);
        var foodCovers = await GetCoverMapAsync(MediaOwnerType.Food, foodIds, cancellationToken);

        var dayDtos = new List<TripDayDto>();

        foreach (var day in trip.Days.OrderBy(d => d.DayNumber))
        {
            var itemDtos = new List<TripItemDto>();
            foreach (var item in day.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedAt))
            {
                switch (item.TargetType)
                {
                    case FavoriteTargetType.Destination when destinations.TryGetValue(item.TargetId, out var dest):
                        destCovers.TryGetValue(dest.Id, out var destCover);
                        itemDtos.Add(new TripItemDto(
                            item.Id,
                            day.Id,
                            FavoriteTargetType.Destination.ToString(),
                            dest.Id,
                            dest.Slug,
                            dest.Name,
                            $"{dest.Category.Name} - {dest.Region.Name}",
                            destCover.Url ?? dest.CoverImageUrl,
                            destCover.Alt ?? dest.CoverImageAlt ?? dest.Name,
                            dest.Latitude,
                            dest.Longitude,
                            item.SortOrder,
                            item.StartTime,
                            item.Notes));
                        break;

                    case FavoriteTargetType.Accommodation when accommodations.TryGetValue(item.TargetId, out var acc):
                        accCovers.TryGetValue(acc.Id, out var accCover);
                        itemDtos.Add(new TripItemDto(
                            item.Id,
                            day.Id,
                            FavoriteTargetType.Accommodation.ToString(),
                            acc.Id,
                            acc.Slug,
                            acc.Name,
                            $"{acc.Type} - {acc.Destination.Name}",
                            accCover.Url ?? acc.CoverImageUrl,
                            accCover.Alt ?? acc.CoverImageAlt ?? acc.Name,
                            acc.Latitude,
                            acc.Longitude,
                            item.SortOrder,
                            item.StartTime,
                            item.Notes));
                        break;

                    case FavoriteTargetType.Restaurant when restaurants.TryGetValue(item.TargetId, out var rest):
                        restCovers.TryGetValue(rest.Id, out var restCover);
                        itemDtos.Add(new TripItemDto(
                            item.Id,
                            day.Id,
                            FavoriteTargetType.Restaurant.ToString(),
                            rest.Id,
                            rest.Slug,
                            rest.Name,
                            $"{rest.Destination.Name} - {new string('$', Math.Max(1, (int)rest.PriceLevel))}",
                            restCover.Url ?? rest.CoverImageUrl,
                            restCover.Alt ?? rest.CoverImageAlt ?? rest.Name,
                            rest.Latitude,
                            rest.Longitude,
                            item.SortOrder,
                            item.StartTime,
                            item.Notes));
                        break;

                    case FavoriteTargetType.Food when foods.TryGetValue(item.TargetId, out var food):
                        foodCovers.TryGetValue(food.Id, out var foodCover);
                        itemDtos.Add(new TripItemDto(
                            item.Id,
                            day.Id,
                            FavoriteTargetType.Food.ToString(),
                            food.Id,
                            food.Slug,
                            food.Name,
                            food.IsFastingFriendly ? "Fasting-friendly dish" : "Traditional dish",
                            foodCover.Url ?? food.CoverImageUrl,
                            foodCover.Alt ?? food.CoverImageAlt ?? food.Name,
                            null,
                            null,
                            item.SortOrder,
                            item.StartTime,
                            item.Notes));
                        break;
                }
            }

            dayDtos.Add(new TripDayDto(day.Id, day.DayNumber, day.Title, itemDtos));
        }

        return new TripDetailDto(
            trip.Id,
            trip.Title,
            trip.StartDate,
            trip.EndDate,
            trip.Notes,
            trip.IsPublic,
            trip.IsPublic ? trip.ShareToken : null,
            trip.User.FullName,
            trip.CreatedAt,
            trip.UpdatedAt,
            dayDtos);
    }

    private async Task<bool> TargetExistsAsync(
        FavoriteTargetType targetType,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        return targetType switch
        {
            FavoriteTargetType.Destination => await _dbContext.Destinations
                .AnyAsync(d => d.Id == targetId && d.Status == DestinationStatus.Published, cancellationToken),
            FavoriteTargetType.Accommodation => await _dbContext.Accommodations
                .AnyAsync(a => a.Id == targetId && a.Status == DestinationStatus.Published, cancellationToken),
            FavoriteTargetType.Restaurant => await _dbContext.Restaurants
                .AnyAsync(r => r.Id == targetId && r.Status == DestinationStatus.Published, cancellationToken),
            FavoriteTargetType.Food => await _dbContext.Foods
                .AnyAsync(f => f.Id == targetId && f.Status == DestinationStatus.Published, cancellationToken),
            _ => false
        };
    }

    private async Task<Dictionary<Guid, (string? Url, string? Alt)>> GetCoverMapAsync(
        MediaOwnerType ownerType,
        List<Guid> ownerIds,
        CancellationToken cancellationToken)
    {
        if (ownerIds.Count == 0)
        {
            return new Dictionary<Guid, (string?, string?)>();
        }

        var rows = await _dbContext.Media
            .AsNoTracking()
            .Where(m => m.OwnerType == ownerType && ownerIds.Contains(m.OwnerId))
            .OrderByDescending(m => m.IsCover)
            .ThenBy(m => m.SortOrder)
            .ThenBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(m => m.OwnerId)
            .ToDictionary(
                g => g.Key,
                g => ((string?)g.First().Url, g.First().AltText));
    }

    private static bool TryParseTargetType(string value, out FavoriteTargetType targetType)
    {
        switch (value.Trim().ToLowerInvariant())
        {
            case "destination":
            case "destinations":
                targetType = FavoriteTargetType.Destination;
                return true;
            case "accommodation":
            case "accommodations":
                targetType = FavoriteTargetType.Accommodation;
                return true;
            case "restaurant":
            case "restaurants":
                targetType = FavoriteTargetType.Restaurant;
                return true;
            case "food":
            case "foods":
                targetType = FavoriteTargetType.Food;
                return true;
            default:
                targetType = default;
                return false;
        }
    }

    private static string GenerateShareToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    }
}
