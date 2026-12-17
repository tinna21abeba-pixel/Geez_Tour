using System.Text.RegularExpressions;
using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Accommodations;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Lookups;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace GeezTour.Api.Services;

public partial class AccommodationService : IAccommodationService
{
    private readonly AppDbContext _dbContext;

    public AccommodationService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<LookupItemDto>> GetFacilitiesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Facilities
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new LookupItemDto(f.Id, f.Slug, f.Name, f.Description))
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<AccommodationListItemDto>> GetPublishedAsync(
        AccommodationQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryAccommodationsAsync(query, publishedOnly: true, cancellationToken);
    }

    public async Task<AccommodationDetailDto?> GetPublishedBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var accommodation = await _dbContext.Accommodations
            .AsNoTracking()
            .Include(a => a.Destination)
            .Include(a => a.AccommodationFacilities)
                .ThenInclude(af => af.Facility)
            .FirstOrDefaultAsync(
                a => a.Slug == normalizedSlug && a.Status == DestinationStatus.Published,
                cancellationToken);

        if (accommodation is null)
        {
            return null;
        }

        var mediaMap = await GetMediaMapAsync([accommodation.Id], cancellationToken);
        return MapDetail(accommodation, mediaMap.GetValueOrDefault(accommodation.Id));
    }

    public async Task<PagedResult<AccommodationListItemDto>> GetAllForAdminAsync(
        AccommodationQueryParameters query,
        CancellationToken cancellationToken)
    {
        return await QueryAccommodationsAsync(query, publishedOnly: false, cancellationToken);
    }

    public async Task<AccommodationDetailDto?> GetByIdForAdminAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var accommodation = await _dbContext.Accommodations
            .AsNoTracking()
            .Include(a => a.Destination)
            .Include(a => a.AccommodationFacilities)
                .ThenInclude(af => af.Facility)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (accommodation is null)
        {
            return null;
        }

        var mediaMap = await GetMediaMapAsync([accommodation.Id], cancellationToken);
        return MapDetail(accommodation, mediaMap.GetValueOrDefault(accommodation.Id));
    }

    public async Task<ServiceResult<AccommodationDetailDto>> CreateAsync(
        CreateAccommodationRequest request,
        CancellationToken cancellationToken)
    {
        var destinationExists = await _dbContext.Destinations.AnyAsync(d => d.Id == request.DestinationId, cancellationToken);
        if (!destinationExists)
        {
            return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected destination does not exist.");
        }

        var facilityIds = request.FacilityIds.Distinct().ToList();
        if (facilityIds.Count > 0)
        {
            var validCount = await _dbContext.Facilities.CountAsync(f => facilityIds.Contains(f.Id), cancellationToken);
            if (validCount != facilityIds.Count)
            {
                return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more selected facilities do not exist.");
            }
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? GenerateSlug(request.Name)
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Accommodations
            .IgnoreQueryFilters()
            .AnyAsync(a => a.Slug == slug, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status409Conflict, "An accommodation with this slug already exists.");
        }

        var type = Enum.Parse<AccommodationType>(request.Type, ignoreCase: true);
        var status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true);
        var coverUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        var coverAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();

        var accommodation = new Accommodation
        {
            Slug = slug,
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Type = type,
            DestinationId = request.DestinationId,
            Address = request.Address?.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 },
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Website = request.Website?.Trim(),
            PriceMin = request.PriceMin,
            PriceMax = request.PriceMax,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            StarRating = request.StarRating,
            CoverImageUrl = coverUrl,
            CoverImageAlt = coverAlt,
            Status = status,
            AccommodationFacilities = facilityIds
                .Select(fid => new AccommodationFacility { FacilityId = fid })
                .ToList()
        };

        _dbContext.Accommodations.Add(accommodation);

        if (coverUrl is not null)
        {
            _dbContext.Media.Add(new Media
            {
                OwnerType = MediaOwnerType.Accommodation,
                OwnerId = accommodation.Id,
                Url = coverUrl,
                AltText = coverAlt,
                SortOrder = 0,
                IsCover = true
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var created = await GetByIdForAdminAsync(accommodation.Id, cancellationToken);
        return ServiceResult<AccommodationDetailDto>.Success(StatusCodes.Status201Created, created!);
    }

    public async Task<ServiceResult<AccommodationDetailDto>> UpdateAsync(
        Guid id,
        UpdateAccommodationRequest request,
        CancellationToken cancellationToken)
    {
        var accommodation = await _dbContext.Accommodations
            .Include(a => a.AccommodationFacilities)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

        if (accommodation is null)
        {
            return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status404NotFound, "Accommodation not found.");
        }

        var destinationExists = await _dbContext.Destinations.AnyAsync(d => d.Id == request.DestinationId, cancellationToken);
        if (!destinationExists)
        {
            return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status400BadRequest, "Selected destination does not exist.");
        }

        var facilityIds = request.FacilityIds.Distinct().ToList();
        if (facilityIds.Count > 0)
        {
            var validCount = await _dbContext.Facilities.CountAsync(f => facilityIds.Contains(f.Id), cancellationToken);
            if (validCount != facilityIds.Count)
            {
                return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status400BadRequest, "One or more selected facilities do not exist.");
            }
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? accommodation.Slug
            : request.Slug.Trim().ToLowerInvariant();

        var slugTaken = await _dbContext.Accommodations
            .IgnoreQueryFilters()
            .AnyAsync(a => a.Slug == slug && a.Id != id, cancellationToken);
        if (slugTaken)
        {
            return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status409Conflict, "An accommodation with this slug already exists.");
        }

        accommodation.Slug = slug;
        accommodation.Name = request.Name.Trim();
        accommodation.Description = request.Description.Trim();
        accommodation.Type = Enum.Parse<AccommodationType>(request.Type, ignoreCase: true);
        accommodation.DestinationId = request.DestinationId;
        accommodation.Address = request.Address?.Trim();
        accommodation.Latitude = request.Latitude;
        accommodation.Longitude = request.Longitude;
        accommodation.Location = new Point(request.Longitude, request.Latitude) { SRID = 4326 };
        accommodation.Phone = request.Phone?.Trim();
        accommodation.Email = request.Email?.Trim();
        accommodation.Website = request.Website?.Trim();
        accommodation.PriceMin = request.PriceMin;
        accommodation.PriceMax = request.PriceMax;
        accommodation.Currency = request.Currency.Trim().ToUpperInvariant();
        accommodation.StarRating = request.StarRating;
        accommodation.CoverImageUrl = string.IsNullOrWhiteSpace(request.CoverImageUrl) ? null : request.CoverImageUrl.Trim();
        accommodation.CoverImageAlt = string.IsNullOrWhiteSpace(request.CoverImageAlt) ? request.Name.Trim() : request.CoverImageAlt.Trim();
        accommodation.Status = Enum.Parse<DestinationStatus>(request.Status, ignoreCase: true);
        accommodation.UpdatedAt = DateTime.UtcNow;

        accommodation.AccommodationFacilities.Clear();
        foreach (var fid in facilityIds)
        {
            accommodation.AccommodationFacilities.Add(new AccommodationFacility
            {
                AccommodationId = accommodation.Id,
                FacilityId = fid
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(accommodation.Id, cancellationToken);
        return ServiceResult<AccommodationDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<AccommodationDetailDto>> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken)
    {
        var accommodation = await _dbContext.Accommodations.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (accommodation is null)
        {
            return ServiceResult<AccommodationDetailDto>.Failure(StatusCodes.Status404NotFound, "Accommodation not found.");
        }

        accommodation.Status = Enum.Parse<DestinationStatus>(status, ignoreCase: true);
        accommodation.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        var updated = await GetByIdForAdminAsync(accommodation.Id, cancellationToken);
        return ServiceResult<AccommodationDetailDto>.Success(StatusCodes.Status200OK, updated!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var accommodation = await _dbContext.Accommodations.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (accommodation is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Accommodation not found.");
        }

        accommodation.IsDeleted = true;
        accommodation.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    private async Task<PagedResult<AccommodationListItemDto>> QueryAccommodationsAsync(
        AccommodationQueryParameters query,
        bool publishedOnly,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);

        var itemsQuery = _dbContext.Accommodations
            .AsNoTracking()
            .Include(a => a.Destination)
            .Include(a => a.AccommodationFacilities)
                .ThenInclude(af => af.Facility)
            .AsQueryable();

        if (publishedOnly)
        {
            itemsQuery = itemsQuery.Where(a => a.Status == DestinationStatus.Published);
        }
        else if (!string.IsNullOrWhiteSpace(query.Status) &&
                 Enum.TryParse<DestinationStatus>(query.Status.Trim(), ignoreCase: true, out var statusFilter))
        {
            itemsQuery = itemsQuery.Where(a => a.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            itemsQuery = itemsQuery.Where(a =>
                EF.Functions.ILike(a.Name, pattern) ||
                EF.Functions.ILike(a.Description, pattern) ||
                EF.Functions.ILike(a.Destination.Name, pattern) ||
                (a.Address != null && EF.Functions.ILike(a.Address, pattern)));
        }

        if (!string.IsNullOrWhiteSpace(query.Type) &&
            Enum.TryParse<AccommodationType>(query.Type.Trim(), ignoreCase: true, out var typeFilter))
        {
            itemsQuery = itemsQuery.Where(a => a.Type == typeFilter);
        }

        if (!string.IsNullOrWhiteSpace(query.Destination))
        {
            var destinationValue = query.Destination.Trim();
            if (Guid.TryParse(destinationValue, out var destinationId))
            {
                itemsQuery = itemsQuery.Where(a => a.DestinationId == destinationId);
            }
            else
            {
                var destinationSlug = destinationValue.ToLowerInvariant();
                itemsQuery = itemsQuery.Where(a => a.Destination.Slug == destinationSlug);
            }
        }

        if (query.MinPrice.HasValue)
        {
            itemsQuery = itemsQuery.Where(a => a.PriceMax >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            itemsQuery = itemsQuery.Where(a => a.PriceMin <= query.MaxPrice.Value);
        }

        if (query.MinRating.HasValue)
        {
            itemsQuery = itemsQuery.Where(a => a.AverageRating >= query.MinRating.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Facilities))
        {
            var tokens = query.Facilities
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            foreach (var token in tokens)
            {
                if (Guid.TryParse(token, out var facilityId))
                {
                    itemsQuery = itemsQuery.Where(a => a.AccommodationFacilities.Any(af => af.FacilityId == facilityId));
                }
                else
                {
                    var facilitySlug = token.ToLowerInvariant();
                    itemsQuery = itemsQuery.Where(a => a.AccommodationFacilities.Any(af => af.Facility.Slug == facilitySlug));
                }
            }
        }

        itemsQuery = query.Sort?.ToLowerInvariant() switch
        {
            "price_asc" => itemsQuery.OrderBy(a => a.PriceMin).ThenBy(a => a.Name),
            "price_desc" => itemsQuery.OrderByDescending(a => a.PriceMax).ThenBy(a => a.Name),
            "rating" => itemsQuery.OrderByDescending(a => a.AverageRating).ThenBy(a => a.Name),
            "newest" => itemsQuery.OrderByDescending(a => a.CreatedAt).ThenBy(a => a.Name),
            _ => itemsQuery.OrderBy(a => a.Name)
        };

        var totalCount = await itemsQuery.CountAsync(cancellationToken);
        var items = await itemsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var mediaMap = await GetMediaMapAsync(items.Select(a => a.Id).ToList(), cancellationToken);

        return new PagedResult<AccommodationListItemDto>(
            items.Select(a => MapListItem(a, mediaMap.GetValueOrDefault(a.Id))).ToList(),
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
            .Where(m => m.OwnerType == MediaOwnerType.Accommodation && ownerIds.Contains(m.OwnerId))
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
        Accommodation a,
        List<DestinationImageDto>? mediaItems)
    {
        if (mediaItems is { Count: > 0 })
        {
            return mediaItems;
        }

        if (!string.IsNullOrWhiteSpace(a.CoverImageUrl))
        {
            return new[]
            {
                new DestinationImageDto(Guid.Empty, a.CoverImageUrl, a.CoverImageAlt ?? a.Name, true, 0)
            };
        }

        return Array.Empty<DestinationImageDto>();
    }

    private static IReadOnlyList<LookupItemDto> MapFacilities(Accommodation a)
    {
        return a.AccommodationFacilities
            .Select(af => af.Facility)
            .OrderBy(f => f.Name)
            .Select(f => new LookupItemDto(f.Id, f.Slug, f.Name, f.Description))
            .ToList();
    }

    private static AccommodationListItemDto MapListItem(
        Accommodation a,
        List<DestinationImageDto>? mediaItems)
    {
        return new AccommodationListItemDto(
            a.Id,
            a.Slug,
            a.Name,
            a.Description,
            a.Type.ToString(),
            a.DestinationId,
            a.Destination.Name,
            a.Destination.Slug,
            a.Address,
            a.Latitude,
            a.Longitude,
            a.PriceMin,
            a.PriceMax,
            a.Currency,
            a.StarRating,
            a.AverageRating,
            a.ReviewCount,
            a.Status.ToString(),
            MapFacilities(a),
            ResolveImages(a, mediaItems));
    }

    private static AccommodationDetailDto MapDetail(
        Accommodation a,
        List<DestinationImageDto>? mediaItems)
    {
        return new AccommodationDetailDto(
            a.Id,
            a.Slug,
            a.Name,
            a.Description,
            a.Type.ToString(),
            a.DestinationId,
            a.Destination.Name,
            a.Destination.Slug,
            a.Address,
            a.Latitude,
            a.Longitude,
            a.Phone,
            a.Email,
            a.Website,
            a.PriceMin,
            a.PriceMax,
            a.Currency,
            a.StarRating,
            a.AverageRating,
            a.ReviewCount,
            a.Status.ToString(),
            MapFacilities(a),
            ResolveImages(a, mediaItems),
            a.CreatedAt,
            a.UpdatedAt);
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
