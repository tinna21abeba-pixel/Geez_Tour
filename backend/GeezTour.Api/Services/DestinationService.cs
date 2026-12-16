using System.Text.RegularExpressions;
using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Lookups;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace GeezTour.Api.Services;

public partial class DestinationService : IDestinationService
{
    private readonly AppDbContext _dbContext;

    public DestinationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetRegionsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Regions
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new LookupItemDto(r.Id, r.Slug, r.Name, r.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new LookupItemDto(c.Id, c.Slug, c.Name, c.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<DestinationListItemDto>> GetPublishedAsync(
        DestinationQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryDestinationsAsync(query, publishedOnly: true, cancellationToken);
    }

    public async Task<DestinationDetailDto?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var destination = await _dbContext.Destinations
            .AsNoTracking()
            .Include(d => d.Region)
            .Include(d => d.Category)
            .FirstOrDefaultAsync(
                d => d.Slug == normalizedSlug && d.Status == DestinationStatus.Published,
                cancellationToken);

        if (destination is null)
        {
            return null;
        }

        var media = await GetMediaMapAsync([destination.Id], cancellationToken);
        return MapDetail(destination, media.GetValueOrDefault(destination.Id));
    }

    public async Task<PagedResult<DestinationListItemDto>> GetAllForAdminAsync(
        DestinationQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryDestinationsAsync(query, publishedOnly: false, cancellationToken);
    }

    public async Task<DestinationDetailDto?> GetByIdForAdminAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var destination = await _dbContext.Destinations
            .AsNoTracking()
            .Include(d => d.Region)
            .Include(d => d.Category)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

        if (destination is null)
        {
            return null;
        }

        var media = await GetMediaMapAsync([destination.Id], cancellationToken);
        return MapDetail(destination, media.GetValueOrDefault(destination.Id));
    }

    public async Task<ServiceResult<DestinationDetailDto>> CreateAsync(
        CreateDestinationRequest request,
        CancellationToken cancellationToken)
    {
        var regionExists = await _dbContext.Regions.AnyAsync(r => r.Id == request.RegionId, cancellationToken);
        if (!regionExists)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected region does not exist.");
        }

        var categoryExists = await _dbContext.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected category does not exist.");
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? GenerateSlug(request.Name)
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Destinations
            .IgnoreQueryFilters()
            .AnyAsync(d => d.Slug == slug, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status409Conflict, "A destination with this slug already exists.");
        }

        var status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true);
        var coverUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        var coverAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();

        var destination = new Destination
        {
            Slug = slug,
            Name = request.Name.Trim(),
            Summary = request.Summary.Trim(),
            Description = request.Description.Trim(),
            RegionId = request.RegionId,
            CategoryId = request.CategoryId,
            City = request.City?.Trim(),
            Address = request.Address?.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 },
            BestTimeToVisit = request.BestTimeToVisit.Trim(),
            EntryFeeInfo = request.EntryFeeInfo?.Trim(),
            VisitDurationHours = request.VisitDurationHours,
            ElevationM = request.ElevationM,
            CoverImageUrl = coverUrl,
            CoverImageAlt = coverAlt,
            Activities = request.Activities.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).ToList(),
            Status = status
        };

        _dbContext.Destinations.Add(destination);

        if (coverUrl is not null)
        {
            _dbContext.Media.Add(new Media
            {
                OwnerType = MediaOwnerType.Destination,
                OwnerId = destination.Id,
                Url = coverUrl,
                AltText = coverAlt,
                SortOrder = 0,
                IsCover = true
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await GetByIdForAdminAsync(destination.Id, cancellationToken);
        return ServiceResult<DestinationDetailDto>.Success(StatusCodes.Status201Created, created!);
    }

    public async Task<ServiceResult<DestinationDetailDto>> UpdateAsync(
        Guid id,
        UpdateDestinationRequest request,
        CancellationToken cancellationToken)
    {
        var destination = await _dbContext.Destinations.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (destination is null)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status404NotFound, "Destination not found.");
        }

        var regionExists = await _dbContext.Regions.AnyAsync(r => r.Id == request.RegionId, cancellationToken);
        if (!regionExists)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected region does not exist.");
        }

        var categoryExists = await _dbContext.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected category does not exist.");
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? destination.Slug
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Destinations
            .IgnoreQueryFilters()
            .AnyAsync(d => d.Slug == slug && d.Id != id, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status409Conflict, "A destination with this slug already exists.");
        }

        destination.Slug = slug;
        destination.Name = request.Name.Trim();
        destination.Summary = request.Summary.Trim();
        destination.Description = request.Description.Trim();
        destination.RegionId = request.RegionId;
        destination.CategoryId = request.CategoryId;
        destination.City = request.City?.Trim();
        destination.Address = request.Address?.Trim();
        destination.Latitude = request.Latitude;
        destination.Longitude = request.Longitude;
        destination.Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 };
        destination.BestTimeToVisit = request.BestTimeToVisit.Trim();
        destination.EntryFeeInfo = request.EntryFeeInfo?.Trim();
        destination.VisitDurationHours = request.VisitDurationHours;
        destination.ElevationM = request.ElevationM;
        destination.CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        destination.CoverImageAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();
        destination.Activities = request.Activities.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).ToList();
        destination.Status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true);
        destination.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(destination.Id, cancellationToken);
        return ServiceResult<DestinationDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<DestinationDetailDto>> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken)
    {
        var destination = await _dbContext.Destinations.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (destination is null)
        {
            return ServiceResult<DestinationDetailDto>.Failure(StatusCodes.Status404NotFound, "Destination not found.");
        }

        destination.Status = Enum.Parse<DestinationStatus>(status, ignoreCase: true);
        destination.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(destination.Id, cancellationToken);
        return ServiceResult<DestinationDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var destination = await _dbContext.Destinations.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (destination is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Destination not found.");
        }

        destination.IsDeleted = true;
        destination.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    private async Task<PagedResult<DestinationListItemDto>> QueryDestinationsAsync(
        DestinationQueryParameters query,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var itemsQuery = _dbContext.Destinations
            .AsNoTracking()
            .Include(d => d.Region)
            .Include(d => d.Category)
            .AsQueryable();

        if (publishedOnly)
        {
            itemsQuery = itemsQuery.Where(d => d.Status == DestinationStatus.Published);
        }
        else if (!string.IsNullOrWhiteSpace(query.Status) &&
                 Enum.TryParse<DestinationStatus>(query.Status.Trim(), ignoreCase: true, out var statusFilter))
        {
            itemsQuery = itemsQuery.Where(d => d.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            itemsQuery = itemsQuery.Where(d =>
                EF.Functions.ILike(d.Name, pattern) ||
                EF.Functions.ILike(d.Summary, pattern) ||
                EF.Functions.ILike(d.Description, pattern) ||
                (d.City != null && EF.Functions.ILike(d.City, pattern)));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var categoryValue = query.Category.Trim();
            if (Guid.TryParse(categoryValue, out var categoryId))
            {
                itemsQuery = itemsQuery.Where(d => d.CategoryId == categoryId);
            }
            else
            {
                var categorySlug = categoryValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(d => d.Category.Slug == categorySlug);
            }
        }

        if (!string.IsNullOrWhiteSpace(query.Region))
        {
            var regionValue = query.Region.Trim();
            if (Guid.TryParse(regionValue, out var regionId))
            {
                itemsQuery = itemsQuery.Where(d => d.RegionId == regionId);
            }
            else
            {
                var regionSlug = regionValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(d => d.Region.Slug == regionSlug);
            }
        }

        if (!string.IsNullOrWhiteSpace(query.Season))
        {
            var seasonPattern = $"%{query.Season.Trim()}%";
            itemsQuery = itemsQuery.Where(d => EF.Functions.ILike(d.BestTimeToVisit, seasonPattern));
        }

        itemsQuery = query.Sort?.ToLowerInvariant() switch
        {
            "rating" => itemsQuery.OrderByDescending(d => d.AverageRating).ThenBy(d => d.Name),
            "newest" => itemsQuery.OrderByDescending(d => d.CreatedAt).ThenBy(d => d.Name),
            _ => itemsQuery.OrderBy(d => d.Name)
        };

        var totalCount = await itemsQuery.CountAsync(cancellationToken);
        var items = await itemsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var mediaMap = await GetMediaMapAsync(items.Select(d => d.Id).ToList(), cancellationToken);

        return new PagedResult<DestinationListItemDto>(
            items.Select(d => MapListItem(d, mediaMap.GetValueOrDefault(d.Id))).ToList(),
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
            .Where(m => m.OwnerType == MediaOwnerType.Destination && ownerIds.Contains(m.OwnerId))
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
        Destination d,
        List<DestinationImageDto>? mediaItems)
    {
        if (mediaItems is { Count: > 0 })
        {
            return mediaItems;
        }

        if (!string.IsNullOrWhiteSpace(d.CoverImageUrl))
        {
            return new[]
            {
                new DestinationImageDto(Guid.Empty, d.CoverImageUrl, d.CoverImageAlt ?? d.Name, true, 0)
            };
        }

        return Array.Empty<DestinationImageDto>();
    }

    private static DestinationListItemDto MapListItem(
        Destination d,
        List<DestinationImageDto>? mediaItems)
    {
        return new DestinationListItemDto(
            d.Id,
            d.Slug,
            d.Name,
            d.Summary,
            d.Category.Name,
            d.Region.Name,
            d.City,
            d.Latitude,
            d.Longitude,
            d.BestTimeToVisit,
            d.VisitDurationHours,
            d.AverageRating,
            d.ReviewCount,
            d.Status.ToString(),
            ResolveImages(d, mediaItems));
    }

    private static DestinationDetailDto MapDetail(
        Destination d,
        List<DestinationImageDto>? mediaItems)
    {
        return new DestinationDetailDto(
            d.Id,
            d.Slug,
            d.Name,
            d.Summary,
            d.Description,
            d.CategoryId,
            d.Category.Name,
            d.RegionId,
            d.Region.Name,
            d.City,
            d.Address,
            d.Latitude,
            d.Longitude,
            d.BestTimeToVisit,
            d.EntryFeeInfo,
            d.VisitDurationHours,
            d.ElevationM,
            d.AverageRating,
            d.ReviewCount,
            d.Status.ToString(),
            ResolveImages(d, mediaItems),
            d.Activities,
            d.CreatedAt,
            d.UpdatedAt);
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
