using GeezTour.Api.DTOs.Map;

namespace GeezTour.Api.Services;

public interface IMapService
{
    Task<ServiceResult<IReadOnlyList<MapPlaceDto>>> GetPlacesInBoundingBoxAsync(
        string? bbox,
        string? types,
        CancellationToken cancellationToken);

    Task<ServiceResult<IReadOnlyList<MapPlaceDto>>> GetNearbyByDestinationAsync(
        Guid destinationId,
        string? type,
        double radiusKm,
        CancellationToken cancellationToken);

    Task<ServiceResult<IReadOnlyList<MapPlaceDto>>> GetNearbyByCoordinatesAsync(
        double latitude,
        double longitude,
        string? type,
        double radiusKm,
        Guid? excludeDestinationId,
        CancellationToken cancellationToken);
}
