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
        var hasBox = !string.IsNullOrWhiteSpace(bbox);
        double minLon = 0, minLat = 0, maxLon = 0, maxLat = 0;

        if (hasBox && !TryParseBoundingBox(bbox!, out minLon, out minLat, out maxLon, out maxLat))
        {
            return ServiceResult<IReadOnlyList<MapPlaceDto>>.Failure(
                StatusCodes.Status400BadRequest,
                "Invalid bbox parameter. Expected 'minLon,minLat,maxLon,maxLat'.");
        }

        var result = new List<MapPlaceDto>();

        if (requestedTypes.Contains("attraction"))
        {
            var destQuery = _dbContext.Destinations
                .AsNoTracking()
                .Include(d => d.Region)
                .Include(d => d.Category)
                .Where(d => d.Status == DestinationStatus.Published);

            if (hasBox)
            {
                destQuery = destQuery.Where(d =>
                    d.Longitude >= minLon &&
                    d.Longitude <= maxLon &&
                    d.Latitude >= minLat &&
                    d.Latitude <= maxLat);
            }

            var destinations = await destQuery.ToListAsync(cancellationToken);
            var coverMap = await GetCoverMapAsync(
                MediaOwnerType.Destination,
                destinations.Select(d => d.Id).ToList(),
                cancellationToken);

            foreach (var d in destinations)
            {
                coverMap.TryGetValue(d.Id, out var cover);
                result.Add(new MapPlaceDto(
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
                    null));
            }
        }

        if (requestedTypes.Contains("accommodation"))
        {
            var accQuery = _dbContext.Accommodations
                .AsNoTracking()
                .Include(a => a.Destination)
                    .ThenInclude(d => d.Region)
                .Where(a => a.Status == DestinationStatus.Published);

            if (hasBox)
            {
                accQuery = accQuery.Where(a =>
                    a.Longitude >= minLon &&
                    a.Longitude <= maxLon &&
                    a.Latitude >= minLat &&
                    a.Latitude <= maxLat);
            }

            var accommodations = await accQuery.ToListAsync(cancellationToken);
            var coverMap = await GetCoverMapAsync(
                MediaOwnerType.Accommodation,
                accommodations.Select(a => a.Id).ToList(),
                cancellationToken);

            foreach (var a in accommodations)
            {
                coverMap.TryGetValue(a.Id, out var cover);
                result.Add(new MapPlaceDto(
                    a.Id,
                    "accommodation",
                    a.Slug,
                    a.Name,
                    a.Description.Length > 160 ? a.Description[..160] : a.Description,
                    a.Type.ToString(),
                    a.Destination.Region.Name,
                    a.Destination.City ?? a.Destination.Name,
                    a.Latitude,
                    a.Longitude,
                    a.AverageRating,
                    a.ReviewCount,
                    cover.Url ?? a.CoverImageUrl,
                    cover.Alt ?? a.CoverImageAlt ?? a.Name,
                    null,
                    a.PriceMin,
                    a.PriceMax,
                    a.Currency));
            }
        }

        if (requestedTypes.Contains("restaurant"))
        {
            var restQuery = _dbContext.Restaurants
                .AsNoTracking()
                .Include(r => r.Destination)
                    .ThenInclude(d => d.Region)
                .Include(r => r.RestaurantCuisines)
                    .ThenInclude(rc => rc.Cuisine)
                .Where(r => r.Status == DestinationStatus.Published);

            if (hasBox)
            {
                restQuery = restQuery.Where(r =>
                    r.Longitude >= minLon &&
                    r.Longitude <= maxLon &&
                    r.Latitude >= minLat &&
                    r.Latitude <= maxLat);
            }

            var restaurants = await restQuery.ToListAsync(cancellationToken);
            var coverMap = await GetCoverMapAsync(
                MediaOwnerType.Restaurant,
                restaurants.Select(r => r.Id).ToList(),
                cancellationToken);

            foreach (var r in restaurants)
            {
                coverMap.TryGetValue(r.Id, out var cover);
                var cuisineLabel = r.RestaurantCuisines.FirstOrDefault()?.Cuisine.Name ?? "Restaurant";
                result.Add(new MapPlaceDto(
                    r.Id,
                    "restaurant",
                    r.Slug,
                    r.Name,
                    r.Description.Length > 160 ? r.Description[..160] : r.Description,
                    cuisineLabel,
                    r.Destination.Region.Name,
                    r.Destination.City ?? r.Destination.Name,
                    r.Latitude,
                    r.Longitude,
                    r.AverageRating,
                    r.ReviewCount,
                    cover.Url ?? r.CoverImageUrl,
                    cover.Alt ?? r.CoverImageAlt ?? r.Name,
                    null,
                    null,
                    null,
                    null,
                    r.PriceLevel));
            }
        }

        return ServiceResult<IReadOnlyList<MapPlaceDto>>.Success(
            StatusCodes.Status200OK,
            result.OrderBy(p => p.Name).ToList());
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
        var origin = new Point(longitude, latitude) { SRID = 4326 };
        var radiusMeters = radiusKm * 1000.0;
        var result = new List<MapPlaceDto>();

        if (requestedTypes.Contains("attraction"))
        {
            var nearbyDestinations = await _dbContext.Destinations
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

            var coverMap = await GetCoverMapAsync(
                MediaOwnerType.Destination,
                nearbyDestinations.Select(r => r.Id).ToList(),
                cancellationToken);

            foreach (var r in nearbyDestinations)
            {
                coverMap.TryGetValue(r.Id, out var cover);
                result.Add(new MapPlaceDto(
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
                    Math.Round(r.DistanceMeters / 1000.0, 2)));
            }
        }

        if (requestedTypes.Contains("accommodation"))
        {
            var nearbyAccommodations = await _dbContext.Accommodations
                .AsNoTracking()
                .Where(a =>
                    a.Status == DestinationStatus.Published &&
                    a.Location.IsWithinDistance(origin, radiusMeters))
                .OrderBy(a => a.Location.Distance(origin))
                .Select(a => new
                {
                    a.Id,
                    a.Slug,
                    a.Name,
                    a.Description,
                    TypeName = a.Type.ToString(),
                    RegionName = a.Destination.Region.Name,
                    CityName = a.Destination.City ?? a.Destination.Name,
                    a.Latitude,
                    a.Longitude,
                    a.AverageRating,
                    a.ReviewCount,
                    a.CoverImageUrl,
                    a.CoverImageAlt,
                    a.PriceMin,
                    a.PriceMax,
                    a.Currency,
                    DistanceMeters = a.Location.Distance(origin)
                })
                .ToListAsync(cancellationToken);

            var coverMap = await GetCoverMapAsync(
                MediaOwnerType.Accommodation,
                nearbyAccommodations.Select(r => r.Id).ToList(),
                cancellationToken);

            foreach (var a in nearbyAccommodations)
            {
                coverMap.TryGetValue(a.Id, out var cover);
                result.Add(new MapPlaceDto(
                    a.Id,
                    "accommodation",
                    a.Slug,
                    a.Name,
                    a.Description.Length > 160 ? a.Description[..160] : a.Description,
                    a.TypeName,
                    a.RegionName,
                    a.CityName,
                    a.Latitude,
                    a.Longitude,
                    a.AverageRating,
                    a.ReviewCount,
                    cover.Url ?? a.CoverImageUrl,
                    cover.Alt ?? a.CoverImageAlt ?? a.Name,
                    Math.Round(a.DistanceMeters / 1000.0, 2),
                    a.PriceMin,
                    a.PriceMax,
                    a.Currency));
            }
        }

        if (requestedTypes.Contains("restaurant"))
        {
            var nearbyRestaurants = await _dbContext.Restaurants
                .AsNoTracking()
                .Where(r =>
                    r.Status == DestinationStatus.Published &&
                    r.Location.IsWithinDistance(origin, radiusMeters))
                .OrderBy(r => r.Location.Distance(origin))
                .Select(r => new
                {
                    r.Id,
                    r.Slug,
                    r.Name,
                    r.Description,
                    CuisineName = r.RestaurantCuisines.Select(rc => rc.Cuisine.Name).FirstOrDefault() ?? "Restaurant",
                    RegionName = r.Destination.Region.Name,
                    CityName = r.Destination.City ?? r.Destination.Name,
                    r.Latitude,
                    r.Longitude,
                    r.AverageRating,
                    r.ReviewCount,
                    r.CoverImageUrl,
                    r.CoverImageAlt,
                    r.PriceLevel,
                    DistanceMeters = r.Location.Distance(origin)
                })
                .ToListAsync(cancellationToken);

            var coverMap = await GetCoverMapAsync(
                MediaOwnerType.Restaurant,
                nearbyRestaurants.Select(r => r.Id).ToList(),
                cancellationToken);

            foreach (var r in nearbyRestaurants)
            {
                coverMap.TryGetValue(r.Id, out var cover);
                result.Add(new MapPlaceDto(
                    r.Id,
                    "restaurant",
                    r.Slug,
                    r.Name,
                    r.Description.Length > 160 ? r.Description[..160] : r.Description,
                    r.CuisineName,
                    r.RegionName,
                    r.CityName,
                    r.Latitude,
                    r.Longitude,
                    r.AverageRating,
                    r.ReviewCount,
                    cover.Url ?? r.CoverImageUrl,
                    cover.Alt ?? r.CoverImageAlt ?? r.Name,
                    Math.Round(r.DistanceMeters / 1000.0, 2),
                    null,
                    null,
                    null,
                    r.PriceLevel));
            }
        }

        return ServiceResult<IReadOnlyList<MapPlaceDto>>.Success(
            StatusCodes.Status200OK,
            result.OrderBy(p => p.DistanceKm ?? double.MaxValue).ThenBy(p => p.Name).ToList());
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

        var mediaRows = await _dbContext.Media
            .AsNoTracking()
            .Where(m => m.OwnerType == ownerType && ownerIds.Contains(m.OwnerId))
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
