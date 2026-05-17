using Diplom.DTO;

namespace Diplom.Services;

public interface IAuthService
{
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse?> RefreshTokenAsync(RefreshRequest request, CancellationToken ct = default);
}
