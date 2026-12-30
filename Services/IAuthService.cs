using ProjectBrain.Api.DTOs.Auth;

namespace ProjectBrain.Api.Services;

public interface IAuthService
{
    Task<UserResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken);

    Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken);

    Task<UserResponse?> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<UserResponse?> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken);
}