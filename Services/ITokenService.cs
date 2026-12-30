using ProjectBrain.Api.Entities;

namespace ProjectBrain.Api.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}