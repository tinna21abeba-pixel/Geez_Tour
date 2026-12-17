using GeezTour.Api.DTOs.Accommodations;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Lookups;

namespace GeezTour.Api.Services;

public interface IAccommodationService
{
    Task<IReadOnlyList<LookupItemDto>> GetFacilitiesAsync(CancellationToken cancellationToken);
    Task<PagedResult<AccommodationListItemDto>> GetPublishedAsync(AccommodationQueryParameters query, CancellationToken cancellationToken);
    Task<AccommodationDetailDto?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<PagedResult<AccommodationListItemDto>> GetAllForAdminAsync(AccommodationQueryParameters query, CancellationToken cancellationToken);
    Task<AccommodationDetailDto?> GetByIdForAdminAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<AccommodationDetailDto>> CreateAsync(CreateAccommodationRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<AccommodationDetailDto>> UpdateAsync(Guid id, UpdateAccommodationRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<AccommodationDetailDto>> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
