using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Favorites;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Services;

public class FavoriteService : IFavoriteService
{
    private readonly AppDbContext _dbContext;

    public FavoriteService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<IReadOnlyList<FavoriteItemDto>>> GetMyFavoritesAsync(
        Guid userId,
        string? type,
        CancellationToken cancellationToken)
    {
        FavoriteTargetType? filterType = null;
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!TryParseTargetType(type, out var parsedType))
            {
                return ServiceResult<IReadOnlyList<FavoriteItemDto>>.Failure(
                    StatusCodes.Status400BadRequest,
                    "Type must be Destination, Accommodation, Restaurant, or Food.");
            }
            filterType = parsedType;
        }

        var query = _dbContext.Favorites
            .AsNoTracking()
            .Where(f => f.UserId == userId);

        if (filterType.HasValue)
        {
            query = query.Where(f => f.TargetType == filterType.Value);
        }

        var favorites = await query
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

        if (favorites.Count == 0)
        {
            return ServiceResult<IReadOnlyList<FavoriteItemDto>>.Success(
                StatusCodes.Status200OK,
                Array.Empty<FavoriteItemDto>());
        }

        var destinationIds = favorites.Where(f => f.TargetType == FavoriteTargetType.Destination).Select(f => f.TargetId).ToList();
        var accommodationIds = favorites.Where(f => f.TargetType == FavoriteTargetType.Accommodation).Select(f => f.TargetId).ToList();
        var restaurantIds = favorites.Where(f => f.TargetType == FavoriteTargetType.Restaurant).Select(f => f.TargetId).ToList();
        var foodIds = favorites.Where(f => f.TargetType == FavoriteTargetType.Food).Select(f => f.TargetId).ToList();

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

        var items = new List<FavoriteItemDto>();

        foreach (var fav in favorites)
        {
            switch (fav.TargetType)
            {
                case FavoriteTargetType.Destination when destinations.TryGetValue(fav.TargetId, out var dest):
                    destCovers.TryGetValue(dest.Id, out var destCover);
                    items.Add(new FavoriteItemDto(
                        fav.Id,
                        FavoriteTargetType.Destination.ToString(),
                        dest.Id,
                        dest.Slug,
                        dest.Name,
                        dest.Summary,
                        $"{dest.Category.Name} - {dest.Region.Name}",
                        destCover.Url ?? dest.CoverImageUrl,
                        destCover.Alt ?? dest.CoverImageAlt ?? dest.Name,
                        fav.CreatedAt));
                    break;

                case FavoriteTargetType.Accommodation when accommodations.TryGetValue(fav.TargetId, out var acc):
                    accCovers.TryGetValue(acc.Id, out var accCover);
                    items.Add(new FavoriteItemDto(
                        fav.Id,
                        FavoriteTargetType.Accommodation.ToString(),
                        acc.Id,
                        acc.Slug,
                        acc.Name,
                        acc.Description.Length > 150 ? acc.Description[..150] : acc.Description,
                        $"{acc.Type} - {acc.Destination.Name}",
                        accCover.Url ?? acc.CoverImageUrl,
                        accCover.Alt ?? acc.CoverImageAlt ?? acc.Name,
                        fav.CreatedAt));
                    break;

                case FavoriteTargetType.Restaurant when restaurants.TryGetValue(fav.TargetId, out var rest):
                    restCovers.TryGetValue(rest.Id, out var restCover);
                    items.Add(new FavoriteItemDto(
                        fav.Id,
                        FavoriteTargetType.Restaurant.ToString(),
                        rest.Id,
                        rest.Slug,
                        rest.Name,
                        rest.Description.Length > 150 ? rest.Description[..150] : rest.Description,
                        $"{rest.Destination.Name} - {'$'.ToString().PadRight(rest.PriceLevel, '$')}",
                        restCover.Url ?? rest.CoverImageUrl,
                        restCover.Alt ?? rest.CoverImageAlt ?? rest.Name,
                        fav.CreatedAt));
                    break;

                case FavoriteTargetType.Food when foods.TryGetValue(fav.TargetId, out var food):
                    foodCovers.TryGetValue(food.Id, out var foodCover);
                    items.Add(new FavoriteItemDto(
                        fav.Id,
                        FavoriteTargetType.Food.ToString(),
                        food.Id,
                        food.Slug,
                        food.Name,
                        food.Description.Length > 150 ? food.Description[..150] : food.Description,
                        food.IsFastingFriendly ? "Fasting-friendly" : "Traditional dish",
                        foodCover.Url ?? food.CoverImageUrl,
                        foodCover.Alt ?? food.CoverImageAlt ?? food.Name,
                        fav.CreatedAt));
                    break;
            }
        }

        return ServiceResult<IReadOnlyList<FavoriteItemDto>>.Success(StatusCodes.Status200OK, items);
    }

    public async Task<ServiceResult<FavoriteItemDto>> AddFavoriteAsync(
        Guid userId,
        string type,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        if (!TryParseTargetType(type, out var targetType))
        {
            return ServiceResult<FavoriteItemDto>.Failure(
                StatusCodes.Status400BadRequest,
                "Type must be Destination, Accommodation, Restaurant, or Food.");
        }

        var exists = await TargetExistsAsync(targetType, targetId, cancellationToken);
        if (!exists)
        {
            return ServiceResult<FavoriteItemDto>.Failure(
                StatusCodes.Status404NotFound,
                $"{targetType} not found.");
        }

        var existing = await _dbContext.Favorites
            .FirstOrDefaultAsync(
                f => f.UserId == userId && f.TargetType == targetType && f.TargetId == targetId,
                cancellationToken);

        if (existing is null)
        {
            existing = new Favorite
            {
                UserId = userId,
                TargetType = targetType,
                TargetId = targetId
            };
            _dbContext.Favorites.Add(existing);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var all = await GetMyFavoritesAsync(userId, targetType.ToString(), cancellationToken);
        var item = all.Data!.First(i => i.TargetId == targetId);
        return ServiceResult<FavoriteItemDto>.Success(StatusCodes.Status200OK, item);
    }

    public async Task<ServiceResult<bool>> RemoveFavoriteAsync(
        Guid userId,
        string type,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        if (!TryParseTargetType(type, out var targetType))
        {
            return ServiceResult<bool>.Failure(
                StatusCodes.Status400BadRequest,
                "Type must be Destination, Accommodation, Restaurant, or Food.");
        }

        var existing = await _dbContext.Favorites
            .FirstOrDefaultAsync(
                f => f.UserId == userId && f.TargetType == targetType && f.TargetId == targetId,
                cancellationToken);

        if (existing is not null)
        {
            _dbContext.Favorites.Remove(existing);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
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
}
