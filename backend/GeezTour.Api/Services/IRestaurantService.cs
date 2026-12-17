using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Lookups;
using GeezTour.Api.DTOs.Restaurants;

namespace GeezTour.Api.Services;

public interface IRestaurantService
{
    Task<IReadOnlyList<LookupItemDto>> GetCuisinesAsync(CancellationToken cancellationToken);
    Task<PagedResult<RestaurantListItemDto>> GetPublishedAsync(RestaurantQueryParameters query, CancellationToken cancellationToken);
    Task<RestaurantDetailDto?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<PagedResult<RestaurantListItemDto>> GetAllForAdminAsync(RestaurantQueryParameters query, CancellationToken cancellationToken);
    Task<RestaurantDetailDto?> GetByIdForAdminAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<RestaurantDetailDto>> CreateAsync(CreateRestaurantRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<RestaurantDetailDto>> UpdateAsync(Guid id, UpdateRestaurantRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<RestaurantDetailDto>> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
