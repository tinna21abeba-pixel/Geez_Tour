using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Lookups;

namespace GeezTour.Api.Services;

public record ServiceResult<T>(bool Succeeded, int StatusCode, string? ErrorMessage, T? Data)
{
    public static ServiceResult<T> Success(int statusCode, T data) => new(true, statusCode, null, data);
    public static ServiceResult<T> Failure(int statusCode, string errorMessage) => new(false, statusCode, errorMessage, default);
}

public interface IDestinationService
{
    Task<IReadOnlyList<LookupItemDto>> GetRegionsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<LookupItemDto>> GetCategoriesAsync(CancellationToken cancellationToken);
    Task<PagedResult<DestinationListItemDto>> GetPublishedAsync(DestinationQueryParameters query, CancellationToken cancellationToken);
    Task<DestinationDetailDto?> GetPublishedBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<PagedResult<DestinationListItemDto>> GetAllForAdminAsync(DestinationQueryParameters query, CancellationToken cancellationToken);
    Task<DestinationDetailDto?> GetByIdForAdminAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<DestinationDetailDto>> CreateAsync(CreateDestinationRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<DestinationDetailDto>> UpdateAsync(Guid id, UpdateDestinationRequest request, CancellationToken cancellationToken);
    Task<ServiceResult<DestinationDetailDto>> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
