using System.Globalization;
using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Map;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace GeezTour.Api.Services;

public class MapService : IMapService
{
    private readonly AppDbContext _dbContext;

    public MapService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<IReadOnlyList<MapPlaceDto>>> GetPlacesInBoundingBoxAsync(
        string? bbox,
        string? types,
        CancellationToken cancellationToken)
    {
        var requestedTypes = ParseTypes(types);
        if (!requestedTypes.Contains("attraction"))
        {
            return ServiceResult<IReadOnlyList<MapPlaceDto>>.Success(
                StatusCodes.Status200OK,
                Array.Empty<MapPlaceDto>());
        }

        var query = _dbContext.Destinations
            .AsNoTracking()
            .Include(d => d.Region)
            .Include(d => d.Category)
            .Where(d => d.Status == DestinationStatus.Published);

        if (!string.IsNullOrWhiteSpace(bbox))
        {
            if (!TryParseBoundingBox(bbox, out var minLon, out var minLat, out var maxLon, out var maxLat))
            {
                return ServiceResult<IReadOnlyList<MapPlaceDto>>.Failure(
                    StatusCodes.Status400BadRequest,
                    "Invalid bbox parameter. Expected 'minLon,minLat,maxLon,maxLat'.");
            }

            query = query.Where(d =>
                d.Longitude >= minLon &&
                d.Longitude <= maxLon &&
                d.Latitude >= minLat &&
                d.Latitude <= maxLat);
        }

        var destinations = await query
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

        var coverMap = await GetDestinationCoversAsync(destinations.Select(d => d.Id).ToList(), cancellationToken);

        var result = destinations.Select(d =>
        {
            coverMap.TryGetValue(d.Id, out var cover);
            return new MapPlaceDto(
                d.Id,
                "attraction",
                d.Slug,
                d.Name,
                d.Summary,
                d.Category.Name,
                d.Region.Name,
                d.City,
                d.Latitude,
                d.Longitude,
                d.AverageRating,
                d.ReviewCount,
                cover.Url ?? d.CoverImageUrl,
                cover.Alt ?? d.CoverImageAlt ?? d.Name,
                null);
        }).ToList();

        return ServiceResult<IReadOnlyList<MapPlaceDto>>.Success(StatusCodes.Status200OK, result);
    }

    public async Task<ServiceResult<IReadOnlyList<MapPlaceDto>>> GetNearbyByDestinationAsync(
        Guid destinationId,
        string? type,
        double radiusKm,
        CancellationToken cancellationToken)
    {
        var originDestination = await _dbContext.Destinations
            .AsNoTracking()
            .FirstOrDefaultAsync(
                d => d.Id == destinationId && d.Status == DestinationStatus.Published,
                cancellationToken);

        if (originDestination is null)
        {
            return ServiceResult<IReadOnlyList<MapPlaceDto>>.Failure(
                StatusCodes.Status404NotFound,
                "Destination not found.");
        }

        return await GetNearbyByCoordinatesAsync(
            originDestination.Latitude,
            originDestination.Longitude,
            type,
            radiusKm,
            originDestination.Id,
            cancellationToken);
    }

    public async Task<ServiceResult<IReadOnlyList<MapPlaceDto>>> GetNearbyByCoordinatesAsync(
        double latitude,
        double longitude,
        string? type,
        double radiusKm,
        Guid? excludeDestinationId,
        CancellationToken cancellationToken)
    {
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180)
        {
            return ServiceResult<IReadOnlyList<MapPlaceDto>>.Failure(
                StatusCodes.Status400BadRequest,
                "Invalid latitude or longitude coordinates.");
        }

        if (radiusKm is <= 0 or > 2000)
        {
            return ServiceResult<IReadOnlyList<MapPlaceDto>>.Failure(
                StatusCodes.Status400BadRequest,
                "radiusKm must be between 0 and 2000 km.");
        }

        var requestedTypes = ParseTypes(type);
        if (!requestedTypes.Contains("attraction"))
        {
            return ServiceResult<IReadOnlyList<MapPlaceDto>>.Success(
                StatusCodes.Status200OK,
                Array.Empty<MapPlaceDto>());
        }

        var origin = new Point(longitude, latitude) { SRID = 4326 };
        var radiusMeters = radiusKm * 1000.0;

        var nearbyRows = await _dbContext.Destinations
            .AsNoTracking()
            .Where(d =>
                d.Status == DestinationStatus.Published &&
                (!excludeDestinationId.HasValue || d.Id != excludeDestinationId.Value) &&
                d.Location.IsWithinDistance(origin, radiusMeters))
            .OrderBy(d => d.Location.Distance(origin))
            .Select(d => new
            {
                d.Id,
                d.Slug,
                d.Name,
                d.Summary,
                CategoryName = d.Category.Name,
                RegionName = d.Region.Name,
                d.City,
                d.Latitude,
                d.Longitude,
                d.AverageRating,
                d.ReviewCount,
                d.CoverImageUrl,
                d.CoverImageAlt,
                DistanceMeters = d.Location.Distance(origin)
            })
            .ToListAsync(cancellationToken);

        var coverMap = await GetDestinationCoversAsync(nearbyRows.Select(r => r.Id).ToList(), cancellationToken);

        var result = nearbyRows.Select(r =>
        {
            coverMap.TryGetValue(r.Id, out var cover);
            return new MapPlaceDto(
                r.Id,
                "attraction",
                r.Slug,
                r.Name,
                r.Summary,
                r.CategoryName,
                r.RegionName,
                r.City,
                r.Latitude,
                r.Longitude,
                r.AverageRating,
                r.ReviewCount,
                cover.Url ?? r.CoverImageUrl,
                cover.Alt ?? r.CoverImageAlt ?? r.Name,
                Math.Round(r.DistanceMeters / 1000.0, 2));
        }).ToList();

        return ServiceResult<IReadOnlyList<MapPlaceDto>>.Success(StatusCodes.Status200OK, result);
    }

    private async Task<Dictionary<Guid, (string? Url, string? Alt)>> GetDestinationCoversAsync(
        List<Guid> destinationIds,
        CancellationToken cancellationToken)
    {
        if (destinationIds.Count == 0)
        {
            return new Dictionary<Guid, (string?, string?)>();
        }

        var mediaRows = await _dbContext.Media
            .AsNoTracking()
            .Where(m => m.OwnerType == MediaOwnerType.Destination && destinationIds.Contains(m.OwnerId))
            .OrderByDescending(m => m.IsCover)
            .ThenBy(m => m.SortOrder)
            .ThenBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

        return mediaRows
            .GroupBy(m => m.OwnerId)
            .ToDictionary(
                g => g.Key,
                g => ((string?)g.First().Url, g.First().AltText));
    }

    private static HashSet<string> ParseTypes(string? types)
    {
        if (string.IsNullOrWhiteSpace(types))
        {
            return ["attraction", "accommodation", "restaurant"];
        }

        var parsed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = types.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            switch (part.ToLowerInvariant())
            {
                case "attraction":
                case "attractions":
                case "destination":
                case "destinations":
                    parsed.Add("attraction");
                    break;
                case "accommodation":
                case "accommodations":
                    parsed.Add("accommodation");
                    break;
                case "restaurant":
                case "restaurants":
                    parsed.Add("restaurant");
                    break;
            }
        }

        return parsed;
    }

    private static bool TryParseBoundingBox(
        string bbox,
        out double minLon,
        out double minLat,
        out double maxLon,
        out double maxLat)
    {
        minLon = 0;
        minLat = 0;
        maxLon = 0;
        maxLat = 0;

        var parts = bbox.Split(',', StringSplitOptions.TrimEntries);
        if (parts.Length != 4)
        {
            return false;
        }

        if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out minLon) ||
            !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out minLat) ||
            !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out maxLon) ||
            !double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out maxLat))
        {
            return false;
        }

        if (minLon is < -180 or > 180 || maxLon is < -180 or > 180 ||
            minLat is < -90 or > 90 || maxLat is < -90 or > 90)
        {
            return false;
        }

        return minLon <= maxLon && minLat <= maxLat;
    }
}
