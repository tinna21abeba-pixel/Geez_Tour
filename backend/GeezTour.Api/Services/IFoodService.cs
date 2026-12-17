using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Foods;
using GeezTour.Api.DTOs.Lookups;

namespace GeezTour.Api.Services;

public interface IFoodService
{
    Task<IReadOnlyList<LookupItemDto>> GetDietaryTagsAsync(CancellationToken cancellationToken);
    Task<PagedResult<FoodListItemDto>> GetPublishedAsync(FoodQueryParameters query, CancellationToken cancellationToken);
    Task<FoodDetailDto?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<PagedResult<FoodListItemDto>> GetAllForAdminAsync(FoodQueryParameters query, CancellationToken cancellationToken);
    Task<FoodDetailDto?> GetByIdForAdminAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<FoodDetailDto>> CreateAsync(CreateFoodRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<FoodDetailDto>> UpdateAsync(Guid id, UpdateFoodRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<FoodDetailDto>> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
