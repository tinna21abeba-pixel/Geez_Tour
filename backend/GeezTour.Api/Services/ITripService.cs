using GeezTour.Api.DTOs.Trips;

namespace GeezTour.Api.Services;

public interface ITripService
{
    Task<ServiceResult<IReadOnlyList<TripSummaryDto>>> GetMyTripsAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDetailDto>> GetTripByIdAsync(
        Guid userId,
        Guid tripId,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDetailDto>> GetSharedTripAsync(
        string token,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDetailDto>> CreateTripAsync(
        Guid userId,
        CreateTripRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDetailDto>> UpdateTripAsync(
        Guid userId,
        Guid tripId,
        UpdateTripRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDetailDto>> UpdateShareAsync(
        Guid userId,
        Guid tripId,
        UpdateTripShareRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<bool>> DeleteTripAsync(
        Guid userId,
        Guid tripId,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDayDto>> AddDayAsync(
        Guid userId,
        Guid tripId,
        CreateTripDayRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDayDto>> UpdateDayAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        UpdateTripDayRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<bool>> DeleteDayAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripItemDto>> AddItemAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        CreateTripItemRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripItemDto>> UpdateItemAsync(
        Guid userId,
        Guid tripId,
        Guid itemId,
        UpdateTripItemRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<TripDayDto>> ReorderDayItemsAsync(
        Guid userId,
        Guid tripId,
        Guid dayId,
        ReorderTripItemsRequest request,
        CancellationToken cancellationToken);

    Task<ServiceResult<bool>> DeleteItemAsync(
        Guid userId,
        Guid tripId,
        Guid itemId,
        CancellationToken cancellationToken);
}
