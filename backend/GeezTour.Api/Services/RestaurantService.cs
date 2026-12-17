using System.Text.Json;
using System.Text.RegularExpressions;
using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Lookups;
using GeezTour.Api.DTOs.Restaurants;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace GeezTour.Api.Services;

public partial class RestaurantService : IRestaurantService
{
    private readonly AppDbContext _dbContext;

    public RestaurantService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetCuisinesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Cuisines
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new LookupItemDto(c.Id, c.Slug, c.Name, c.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<RestaurantListItemDto>> GetPublishedAsync(
        RestaurantQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryRestaurantsAsync(query, publishedOnly: true, cancellationToken);
    }

    public async Task<RestaurantDetailDto?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var restaurant = await _dbContext.Restaurants
            .AsNoTracking()
            .Include(r => r.Destination)
            .Include(r => r.RestaurantCuisines)
                .ThenInclude(rc => rc.Cuisine)
            .Include(r => r.RestaurantFoods)
                .ThenInclude(rf => rf.Food)
            .FirstOrDefaultAsync(
                r => r.Slug == normalizedSlug && r.Status == DestinationStatus.Published,
                cancellationToken);

        if (restaurant is null)
        {
            return null;
        }

        var mediaMap = await GetMediaMapAsync([restaurant.Id], cancellationToken);
        return MapDetail(restaurant, mediaMap.GetValueOrDefault(restaurant.Id), publishedLinksOnly: true);
    }

    public async Task<PagedResult<RestaurantListItemDto>> GetAllForAdminAsync(
        RestaurantQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryRestaurantsAsync(query, publishedOnly: false, cancellationToken);
    }

    public async Task<RestaurantDetailDto?> GetByIdForAdminAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var restaurant = await _dbContext.Restaurants
            .AsNoTracking()
            .Include(r => r.Destination)
            .Include(r => r.RestaurantCuisines)
                .ThenInclude(rc => rc.Cuisine)
            .Include(r => r.RestaurantFoods)
                .ThenInclude(rf => rf.Food)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (restaurant is null)
        {
            return null;
        }

        var mediaMap = await GetMediaMapAsync([restaurant.Id], cancellationToken);
        return MapDetail(restaurant, mediaMap.GetValueOrDefault(restaurant.Id), publishedLinksOnly: false);
    }

    public async Task<ServiceResult<RestaurantDetailDto>> CreateAsync(
        CreateRestaurantRequest request,
        CancellationToken cancellationToken)
    {
        var destinationExists = await _dbContext.Destinations.AnyAsync(d => d.Id == request.DestinationId, cancellationToken);
        if (!destinationExists)
        {
            return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected destination does not exist.");
        }

        var cuisineIds = request.CuisineIds.Distinct().ToList();
        if (cuisineIds.Count > 0)
        {
            var validCuisines = await _dbContext.Cuisines.CountAsync(c => cuisineIds.Contains(c.Id), cancellationToken);
            if (validCuisines != cuisineIds.Count)
            {
                return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more selected cuisines do not exist.");
            }
        }

        var foodIds = request.FoodIds.Distinct().ToList();
        if (foodIds.Count > 0)
        {
            var validFoods = await _dbContext.Foods.CountAsync(f => foodIds.Contains(f.Id), cancellationToken);
            if (validFoods != foodIds.Count)
            {
                return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more selected foods do not exist.");
            }
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? GenerateSlug(request.Name)
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Restaurants
            .IgnoreQueryFilters()
            .AnyAsync(r => r.Slug == slug, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status409Conflict, "A restaurant with this slug already exists.");
        }

        var coverUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        var coverAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();

        var restaurant = new Restaurant
        {
            Slug = slug,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            DestinationId = request.DestinationId,
            Address = request.Address?.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 },
            Phone = request.Phone?.Trim(),
            OpeningHoursJson = JsonSerializer.Serialize(request.OpeningHours ?? new Dictionary<string, string>()),
            PriceLevel = request.PriceLevel,
            CoverImageUrl = coverUrl,
            CoverImageAlt = coverAlt,
            Status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true),
            RestaurantCuisines = cuisineIds.Select(id => new RestaurantCuisine { CuisineId = id }).ToList(),
            RestaurantFoods = foodIds.Select(id => new RestaurantFood { FoodId = id }).ToList()
        };

        _dbContext.Restaurants.Add(restaurant);

        if (coverUrl is not null)
        {
            _dbContext.Media.Add(new Media
            {
                OwnerType = MediaOwnerType.Restaurant,
                OwnerId = restaurant.Id,
                Url = coverUrl,
                AltText = coverAlt,
                SortOrder = 0,
                IsCover = true
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await GetByIdForAdminAsync(restaurant.Id, cancellationToken);
        return ServiceResult<RestaurantDetailDto>.Success(StatusCodes.Status201Created, created!);
    }

    public async Task<ServiceResult<RestaurantDetailDto>> UpdateAsync(
        Guid id,
        UpdateRestaurantRequest request,
        CancellationToken cancellationToken)
    {
        var restaurant = await _dbContext.Restaurants
            .Include(r => r.RestaurantCuisines)
            .Include(r => r.RestaurantFoods)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (restaurant is null)
        {
            return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status404NotFound, "Restaurant not found.");
        }

        var destinationExists = await _dbContext.Destinations.AnyAsync(d => d.Id == request.DestinationId, cancellationToken);
        if (!destinationExists)
        {
            return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected destination does not exist.");
        }

        var cuisineIds = request.CuisineIds.Distinct().ToList();
        if (cuisineIds.Count > 0)
        {
            var validCuisines = await _dbContext.Cuisines.CountAsync(c => cuisineIds.Contains(c.Id), cancellationToken);
            if (validCuisines != cuisineIds.Count)
            {
                return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more selected cuisines do not exist.");
            }
        }

        var foodIds = request.FoodIds.Distinct().ToList();
        if (foodIds.Count > 0)
        {
            var validFoods = await _dbContext.Foods.CountAsync(f => foodIds.Contains(f.Id), cancellationToken);
            if (validFoods != foodIds.Count)
            {
                return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more selected foods do not exist.");
            }
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? restaurant.Slug
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Restaurants
            .IgnoreQueryFilters()
            .AnyAsync(r => r.Slug == slug && r.Id != id, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status409Conflict, "A restaurant with this slug already exists.");
        }

        restaurant.Slug = slug;
        restaurant.Name = request.Name.Trim();
        restaurant.Description = request.Description.Trim();
        restaurant.DestinationId = request.DestinationId;
        restaurant.Address = request.Address?.Trim();
        restaurant.Latitude = request.Latitude;
        restaurant.Longitude = request.Longitude;
        restaurant.Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 };
        restaurant.Phone = request.Phone?.Trim();
        restaurant.OpeningHoursJson = JsonSerializer.Serialize(request.OpeningHours ?? new Dictionary<string, string>());
        restaurant.PriceLevel = request.PriceLevel;
        restaurant.CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        restaurant.CoverImageAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();
        restaurant.Status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true);
        restaurant.UpdatedAt = DateTime.UtcNow;

        restaurant.RestaurantCuisines.Clear();
        foreach (var cuisineId in cuisineIds)
        {
            restaurant.RestaurantCuisines.Add(new RestaurantCuisine { RestaurantId = restaurant.Id, CuisineId = cuisineId });
        }

        restaurant.RestaurantFoods.Clear();
        foreach (var foodId in foodIds)
        {
            restaurant.RestaurantFoods.Add(new RestaurantFood { RestaurantId = restaurant.Id, FoodId = foodId });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(restaurant.Id, cancellationToken);
        return ServiceResult<RestaurantDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<RestaurantDetailDto>> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken)
    {
        var restaurant = await _dbContext.Restaurants.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (restaurant is null)
        {
            return ServiceResult<RestaurantDetailDto>.Failure(StatusCodes.Status404NotFound, "Restaurant not found.");
        }

        restaurant.Status = Enum.Parse<DestinationStatus>(status, ignoreCase: true);
        restaurant.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(restaurant.Id, cancellationToken);
        return ServiceResult<RestaurantDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var restaurant = await _dbContext.Restaurants.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (restaurant is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Restaurant not found.");
        }

        restaurant.IsDeleted = true;
        restaurant.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    private async Task<PagedResult<RestaurantListItemDto>> QueryRestaurantsAsync(
        RestaurantQueryParameters query,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var itemsQuery = _dbContext.Restaurants
            .AsNoTracking()
            .Include(r => r.Destination)
            .Include(r => r.RestaurantCuisines)
                .ThenInclude(rc => rc.Cuisine)
            .AsQueryable();

        if (publishedOnly)
        {
            itemsQuery = itemsQuery.Where(r => r.Status == DestinationStatus.Published);
        }
        else if (!string.IsNullOrWhiteSpace(query.Status) &&
                 Enum.TryParse<DestinationStatus>(query.Status.Trim(), ignoreCase: true, out var statusFilter))
        {
            itemsQuery = itemsQuery.Where(r => r.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            itemsQuery = itemsQuery.Where(r =>
                EF.Functions.ILike(r.Name, pattern) ||
                EF.Functions.ILike(r.Description, pattern) ||
                EF.Functions.ILike(r.Destination.Name, pattern) ||
                (r.Address != null && EF.Functions.ILike(r.Address, pattern)));
        }

        if (!string.IsNullOrWhiteSpace(query.Cuisine))
        {
            var cuisineValue = query.Cuisine.Trim();
            if (Guid.TryParse(cuisineValue, out var cuisineId))
            {
                itemsQuery = itemsQuery.Where(r => r.RestaurantCuisines.Any(rc => rc.CuisineId == cuisineId));
            }
            else
            {
                var cuisineSlug = cuisineValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(r => r.RestaurantCuisines.Any(rc => rc.Cuisine.Slug == cuisineSlug));
            }
        }

        if (query.PriceLevel.HasValue)
        {
            itemsQuery = itemsQuery.Where(r => r.PriceLevel == query.PriceLevel.Value);
        }

        if (query.MinRating.HasValue)
        {
            itemsQuery = itemsQuery.Where(r => r.AverageRating >= query.MinRating.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.DietaryTag))
        {
            var tagValue = query.DietaryTag.Trim();
            if (Guid.TryParse(tagValue, out var tagId))
            {
                itemsQuery = itemsQuery.Where(r =>
                    r.RestaurantFoods.Any(rf =>
                        rf.Food.Status == DestinationStatus.Published &&
                        rf.Food.FoodDietaryTags.Any(fdt => fdt.DietaryTagId == tagId)));
            }
            else
            {
                var tagSlug = tagValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(r =>
                    r.RestaurantFoods.Any(rf =>
                        rf.Food.Status == DestinationStatus.Published &&
                        rf.Food.FoodDietaryTags.Any(fdt => fdt.DietaryTag.Slug == tagSlug)));
            }
        }

        if (!string.IsNullOrWhiteSpace(query.Destination))
        {
            var destinationValue = query.Destination.Trim();
            if (Guid.TryParse(destinationValue, out var destinationId))
            {
                itemsQuery = itemsQuery.Where(r => r.DestinationId == destinationId);
            }
            else
            {
                var destinationSlug = destinationValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(r => r.Destination.Slug == destinationSlug);
            }
        }

        itemsQuery = query.Sort?.ToLowerInvariant() switch
        {
            "price_asc" => itemsQuery.OrderBy(r => r.PriceLevel).ThenBy(r => r.Name),
            "price_desc" => itemsQuery.OrderByDescending(r => r.PriceLevel).ThenBy(r => r.Name),
            "rating" => itemsQuery.OrderByDescending(r => r.AverageRating).ThenBy(r => r.Name),
            "newest" => itemsQuery.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Name),
            _ => itemsQuery.OrderBy(r => r.Name)
        };

        var totalCount = await itemsQuery.CountAsync(cancellationToken);
        var items = await itemsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var mediaMap = await GetMediaMapAsync(items.Select(r => r.Id).ToList(), cancellationToken);

        return new PagedResult<RestaurantListItemDto>(
            items.Select(r => MapListItem(r, mediaMap.GetValueOrDefault(r.Id))).ToList(),
            page,
            pageSize,
            totalCount);
    }

    private async Task<Dictionary<Guid, List<DestinationImageDto>>> GetMediaMapAsync(
        List<Guid> ownerIds,
        CancellationToken cancellationToken)
    {
        if (ownerIds.Count == 0)
        {
            return new Dictionary<Guid, List<DestinationImageDto>>();
        }

        var rows = await _dbContext.Media
            .AsNoTracking()
            .Where(m => m.OwnerType == MediaOwnerType.Restaurant && ownerIds.Contains(m.OwnerId))
            .OrderByDescending(m => m.IsCover)
            .ThenBy(m => m.SortOrder)
            .ThenBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(m => m.OwnerId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(m => new DestinationImageDto(
                    m.Id,
                    m.Url,
                    m.AltText ?? string.Empty,
                    m.IsCover,
                    m.SortOrder)).ToList());
    }

    private static IReadOnlyList<DestinationImageDto> ResolveImages(
        Restaurant r,
        List<DestinationImageDto>? mediaItems)
    {
        if (mediaItems is { Count: > 0 })
        {
            return mediaItems;
        }

        if (!string.IsNullOrWhiteSpace(r.CoverImageUrl))
        {
            return new[]
            {
                new DestinationImageDto(Guid.Empty, r.CoverImageUrl, r.CoverImageAlt ?? r.Name, true, 0)
            };
        }

        return Array.Empty<DestinationImageDto>();
    }

    private static IReadOnlyList<LookupItemDto> MapCuisines(Restaurant r)
    {
        return r.RestaurantCuisines
            .Select(rc => rc.Cuisine)
            .OrderBy(c => c.Name)
            .Select(c => new LookupItemDto(c.Id, c.Slug, c.Name, c.Description))
            .ToList();
    }

    private static Dictionary<string, string> ParseOpeningHours(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<string, string>();
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }

    private static RestaurantListItemDto MapListItem(
        Restaurant r,
        List<DestinationImageDto>? mediaItems)
    {
        return new RestaurantListItemDto(
            r.Id,
            r.Slug,
            r.Name,
            r.Description,
            r.DestinationId,
            r.Destination.Name,
            r.Destination.Slug,
            r.Address,
            r.Latitude,
            r.Longitude,
            r.PriceLevel,
            r.AverageRating,
            r.ReviewCount,
            r.Status.ToString(),
            MapCuisines(r),
            ResolveImages(r, mediaItems));
    }

    private static RestaurantDetailDto MapDetail(
        Restaurant r,
        List<DestinationImageDto>? mediaItems,
        bool publishedLinksOnly)
    {
        var foods = r.RestaurantFoods
            .Select(rf => rf.Food)
            .Where(f => !publishedLinksOnly || f.Status == DestinationStatus.Published)
            .OrderBy(f => f.Name)
            .Select(f => new LinkedFoodDto(
                f.Id,
                f.Slug,
                f.Name,
                f.IsVegetarian,
                f.IsFastingFriendly,
                f.CoverImageUrl))
            .ToList();

        return new RestaurantDetailDto(
            r.Id,
            r.Slug,
            r.Name,
            r.Description,
            r.DestinationId,
            r.Destination.Name,
            r.Destination.Slug,
            r.Address,
            r.Latitude,
            r.Longitude,
            r.Phone,
            ParseOpeningHours(r.OpeningHoursJson),
            r.PriceLevel,
            r.AverageRating,
            r.ReviewCount,
            r.Status.ToString(),
            MapCuisines(r),
            ResolveImages(r, mediaItems),
            foods,
            r.CreatedAt,
            r.UpdatedAt);
    }

    private static string GenerateSlug(string name)
    {
        var lower = name.Trim().ToLowerInvariant();
        var replaced = NonAlphanumericRegex().Replace(lower, "-");
        return replaced.Trim('-');
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();
}
