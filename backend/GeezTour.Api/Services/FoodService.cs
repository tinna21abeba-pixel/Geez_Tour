using System.Text.RegularExpressions;
using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Foods;
using GeezTour.Api.DTOs.Lookups;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Services;

public partial class FoodService : IFoodService
{
    private readonly AppDbContext _dbContext;

    public FoodService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetDietaryTagsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.DietaryTags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new LookupItemDto(t.Id, t.Slug, t.Name, t.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<FoodListItemDto>> GetPublishedAsync(
        FoodQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryFoodsAsync(query, publishedOnly: true, cancellationToken);
    }

    public async Task<FoodDetailDto?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var food = await _dbContext.Foods
            .AsNoTracking()
            .Include(f => f.FoodDietaryTags)
                .ThenInclude(fdt => fdt.DietaryTag)
            .Include(f => f.DestinationFoods)
                .ThenInclude(df => df.Destination)
                    .ThenInclude(d => d.Region)
            .Include(f => f.RestaurantFoods)
                .ThenInclude(rf => rf.Restaurant)
                    .ThenInclude(r => r.Destination)
            .FirstOrDefaultAsync(
                f => f.Slug == normalizedSlug && f.Status == DestinationStatus.Published,
                cancellationToken);

        if (food is null)
        {
            return null;
        }

        var mediaMap = await GetMediaMapAsync([food.Id], cancellationToken);
        return MapDetail(food, mediaMap.GetValueOrDefault(food.Id), publishedLinksOnly: true);
    }

    public async Task<PagedResult<FoodListItemDto>> GetAllForAdminAsync(
        FoodQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryFoodsAsync(query, publishedOnly: false, cancellationToken);
    }

    public async Task<FoodDetailDto?> GetByIdForAdminAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var food = await _dbContext.Foods
            .AsNoTracking()
            .Include(f => f.FoodDietaryTags)
                .ThenInclude(fdt => fdt.DietaryTag)
            .Include(f => f.DestinationFoods)
                .ThenInclude(df => df.Destination)
                    .ThenInclude(d => d.Region)
            .Include(f => f.RestaurantFoods)
                .ThenInclude(rf => rf.Restaurant)
                    .ThenInclude(r => r.Destination)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

        if (food is null)
        {
            return null;
        }

        var mediaMap = await GetMediaMapAsync([food.Id], cancellationToken);
        return MapDetail(food, mediaMap.GetValueOrDefault(food.Id), publishedLinksOnly: false);
    }

    public async Task<ServiceResult<FoodDetailDto>> CreateAsync(
        CreateFoodRequest request,
        CancellationToken cancellationToken)
    {
        var tagIds = request.DietaryTagIds.Distinct().ToList();
        if (tagIds.Count > 0)
        {
            var validTags = await _dbContext.DietaryTags.CountAsync(t => tagIds.Contains(t.Id), cancellationToken);
            if (validTags != tagIds.Count)
            {
                return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more dietary tags do not exist.");
            }
        }

        var destinationIds = request.DestinationIds.Distinct().ToList();
        if (destinationIds.Count > 0)
        {
            var validDests = await _dbContext.Destinations.CountAsync(d => destinationIds.Contains(d.Id), cancellationToken);
            if (validDests != destinationIds.Count)
            {
                return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more destinations do not exist.");
            }
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? GenerateSlug(request.Name)
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Foods
            .IgnoreQueryFilters()
            .AnyAsync(f => f.Slug == slug, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status409Conflict, "A food with this slug already exists.");
        }

        var coverUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        var coverAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();

        var food = new Food
        {
            Slug = slug,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            CulturalBackground = request.CulturalBackground.Trim(),
            Ingredients = request.Ingredients.Where(i => !string.IsNullOrWhiteSpace(i)).Select(i => i.Trim()).ToList(),
            IsVegetarian = request.IsVegetarian,
            IsFastingFriendly = request.IsFastingFriendly,
            CoverImageUrl = coverUrl,
            CoverImageAlt = coverAlt,
            Status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true),
            FoodDietaryTags = tagIds.Select(id => new FoodDietaryTag { DietaryTagId = id }).ToList(),
            DestinationFoods = destinationIds.Select(id => new DestinationFood { DestinationId = id }).ToList()
        };

        _dbContext.Foods.Add(food);

        if (coverUrl is not null)
        {
            _dbContext.Media.Add(new Media
            {
                OwnerType = MediaOwnerType.Food,
                OwnerId = food.Id,
                Url = coverUrl,
                AltText = coverAlt,
                SortOrder = 0,
                IsCover = true
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await GetByIdForAdminAsync(food.Id, cancellationToken);
        return ServiceResult<FoodDetailDto>.Success(StatusCodes.Status201Created, created!);
    }

    public async Task<ServiceResult<FoodDetailDto>> UpdateAsync(
        Guid id,
        UpdateFoodRequest request,
        CancellationToken cancellationToken)
    {
        var food = await _dbContext.Foods
            .Include(f => f.FoodDietaryTags)
            .Include(f => f.DestinationFoods)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);

        if (food is null)
        {
            return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status404NotFound, "Food not found.");
        }

        var tagIds = request.DietaryTagIds.Distinct().ToList();
        if (tagIds.Count > 0)
        {
            var validTags = await _dbContext.DietaryTags.CountAsync(t => tagIds.Contains(t.Id), cancellationToken);
            if (validTags != tagIds.Count)
            {
                return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more dietary tags do not exist.");
            }
        }

        var destinationIds = request.DestinationIds.Distinct().ToList();
        if (destinationIds.Count > 0)
        {
            var validDests = await _dbContext.Destinations.CountAsync(d => destinationIds.Contains(d.Id), cancellationToken);
            if (validDests != destinationIds.Count)
            {
                return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more destinations do not exist.");
            }
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? food.Slug
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Foods
            .IgnoreQueryFilters()
            .AnyAsync(f => f.Slug == slug && f.Id != id, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status409Conflict, "A food with this slug already exists.");
        }

        food.Slug = slug;
        food.Name = request.Name.Trim();
        food.Description = request.Description.Trim();
        food.CulturalBackground = request.CulturalBackground.Trim();
        food.Ingredients = request.Ingredients.Where(i => !string.IsNullOrWhiteSpace(i)).Select(i => i.Trim()).ToList();
        food.IsVegetarian = request.IsVegetarian;
        food.IsFastingFriendly = request.IsFastingFriendly;
        food.CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        food.CoverImageAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();
        food.Status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true);
        food.UpdatedAt = DateTime.UtcNow;

        food.FoodDietaryTags.Clear();
        foreach (var tagId in tagIds)
        {
            food.FoodDietaryTags.Add(new FoodDietaryTag { FoodId = food.Id, DietaryTagId = tagId });
        }

        food.DestinationFoods.Clear();
        foreach (var destId in destinationIds)
        {
            food.DestinationFoods.Add(new DestinationFood { FoodId = food.Id, DestinationId = destId });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(food.Id, cancellationToken);
        return ServiceResult<FoodDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<FoodDetailDto>> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken)
    {
        var food = await _dbContext.Foods.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (food is null)
        {
            return ServiceResult<FoodDetailDto>.Failure(StatusCodes.Status404NotFound, "Food not found.");
        }

        food.Status = Enum.Parse<DestinationStatus>(status, ignoreCase: true);
        food.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(food.Id, cancellationToken);
        return ServiceResult<FoodDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var food = await _dbContext.Foods.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (food is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Food not found.");
        }

        food.IsDeleted = true;
        food.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    private async Task<PagedResult<FoodListItemDto>> QueryFoodsAsync(
        FoodQueryParameters query,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var itemsQuery = _dbContext.Foods
            .AsNoTracking()
            .Include(f => f.FoodDietaryTags)
                .ThenInclude(fdt => fdt.DietaryTag)
            .AsQueryable();

        if (publishedOnly)
        {
            itemsQuery = itemsQuery.Where(f => f.Status == DestinationStatus.Published);
        }
        else if (!string.IsNullOrWhiteSpace(query.Status) &&
                 Enum.TryParse<DestinationStatus>(query.Status.Trim(), ignoreCase: true, out var statusFilter))
        {
            itemsQuery = itemsQuery.Where(f => f.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            itemsQuery = itemsQuery.Where(f =>
                EF.Functions.ILike(f.Name, pattern) ||
                EF.Functions.ILike(f.Description, pattern) ||
                EF.Functions.ILike(f.CulturalBackground, pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.DietaryTag))
        {
            var tagValue = query.DietaryTag.Trim();
            if (Guid.TryParse(tagValue, out var tagId))
            {
                itemsQuery = itemsQuery.Where(f => f.FoodDietaryTags.Any(fdt => fdt.DietaryTagId == tagId));
            }
            else
            {
                var tagSlug = tagValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(f => f.FoodDietaryTags.Any(fdt => fdt.DietaryTag.Slug == tagSlug));
            }
        }

        if (!string.IsNullOrWhiteSpace(query.Destination))
        {
            var destValue = query.Destination.Trim();
            if (Guid.TryParse(destValue, out var destId))
            {
                itemsQuery = itemsQuery.Where(f => f.DestinationFoods.Any(df => df.DestinationId == destId));
            }
            else
            {
                var destSlug = destValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(f => f.DestinationFoods.Any(df => df.Destination.Slug == destSlug));
            }
        }

        if (query.IsVegetarian == true)
        {
            itemsQuery = itemsQuery.Where(f => f.IsVegetarian);
        }

        if (query.IsFastingFriendly == true)
        {
            itemsQuery = itemsQuery.Where(f => f.IsFastingFriendly);
        }

        itemsQuery = query.Sort?.ToLowerInvariant() switch
        {
            "newest" => itemsQuery.OrderByDescending(f => f.CreatedAt).ThenBy(f => f.Name),
            _ => itemsQuery.OrderBy(f => f.Name)
        };

        var totalCount = await itemsQuery.CountAsync(cancellationToken);
        var items = await itemsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var mediaMap = await GetMediaMapAsync(items.Select(f => f.Id).ToList(), cancellationToken);

        return new PagedResult<FoodListItemDto>(
            items.Select(f => MapListItem(f, mediaMap.GetValueOrDefault(f.Id))).ToList(),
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
            .Where(m => m.OwnerType == MediaOwnerType.Food && ownerIds.Contains(m.OwnerId))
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
        Food f,
        List<DestinationImageDto>? mediaItems)
    {
        if (mediaItems is { Count: > 0 })
        {
            return mediaItems;
        }

        if (!string.IsNullOrWhiteSpace(f.CoverImageUrl))
        {
            return new[]
            {
                new DestinationImageDto(Guid.Empty, f.CoverImageUrl, f.CoverImageAlt ?? f.Name, true, 0)
            };
        }

        return Array.Empty<DestinationImageDto>();
    }

    private static IReadOnlyList<LookupItemDto> MapTags(Food f)
    {
        return f.FoodDietaryTags
            .Select(fdt => fdt.DietaryTag)
            .OrderBy(t => t.Name)
            .Select(t => new LookupItemDto(t.Id, t.Slug, t.Name, t.Description))
            .ToList();
    }

    private static FoodListItemDto MapListItem(Food f, List<DestinationImageDto>? mediaItems)
    {
        return new FoodListItemDto(
            f.Id,
            f.Slug,
            f.Name,
            f.Description,
            f.CulturalBackground,
            f.Ingredients,
            f.IsVegetarian,
            f.IsFastingFriendly,
            f.Status.ToString(),
            MapTags(f),
            ResolveImages(f, mediaItems));
    }

    private static FoodDetailDto MapDetail(
        Food f,
        List<DestinationImageDto>? mediaItems,
        bool publishedLinksOnly)
    {
        var destinations = f.DestinationFoods
            .Select(df => df.Destination)
            .Where(d => !publishedLinksOnly || d.Status == DestinationStatus.Published)
            .OrderBy(d => d.Name)
            .Select(d => new LinkedDestinationDto(d.Id, d.Slug, d.Name, d.Region.Name))
            .ToList();

        var restaurants = f.RestaurantFoods
            .Select(rf => rf.Restaurant)
            .Where(r => !publishedLinksOnly || r.Status == DestinationStatus.Published)
            .OrderByDescending(r => r.AverageRating)
            .ThenBy(r => r.Name)
            .Select(r => new LinkedRestaurantDto(
                r.Id,
                r.Slug,
                r.Name,
                r.Destination.Name,
                r.PriceLevel,
                r.AverageRating,
                r.CoverImageUrl))
            .ToList();

        return new FoodDetailDto(
            f.Id,
            f.Slug,
            f.Name,
            f.Description,
            f.CulturalBackground,
            f.Ingredients,
            f.IsVegetarian,
            f.IsFastingFriendly,
            f.Status.ToString(),
            MapTags(f),
            ResolveImages(f, mediaItems),
            destinations,
            restaurants,
            f.CreatedAt,
            f.UpdatedAt);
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
