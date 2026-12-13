using ProjectBrain.Api.DTOs.Projects;

namespace ProjectBrain.Api.Services;

public interface IProjectService
{
    Task<List<ProjectListItemResponse>> GetAllAsync(
         string? search,
    string? category,
    CancellationToken cancellationToken);

    Task<ProjectDetailResponse?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken);

    Task<ProjectDetailResponse> CreateAsync(
        CreateProjectRequest request, CancellationToken cancellationToken);

    Task<ProjectDetailResponse?> UpdateAsync(
        Guid projectId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken);

    Task<UpdateProjectPinResponse?> UpdatePinAsync(
        Guid projectId,
        UpdateProjectPinRequest request, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid projectId, CancellationToken cancellationToken);
}
