using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Diplom.DTO;
using Diplom.Entities;
using Diplom.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Diplom.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IConfiguration _configuration;

    public AuthService(IUserRepository userRepository, IConfiguration configuration)
    {
        _userRepository = userRepository;
        _configuration = configuration;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var username = request.Username?.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
            return null;

        var user = await _userRepository.GetByUsernameAsync(username, ct);
        if (user == null)
            return null;
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return null;
        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse?> RefreshTokenAsync(RefreshRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return null;
        var user = await _userRepository.GetByRefreshTokenAsync(request.RefreshToken, ct);
        if (user == null || user.RefreshTokenExpiresAt == null || user.RefreshTokenExpiresAt < DateTime.UtcNow)
            return null;
        return await IssueTokensAsync(user, ct);
    }

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken ct)
    {
        var accessExpires = DateTime.UtcNow.AddMinutes(GetAccessTokenMinutes());
        var refreshToken = GenerateRefreshToken();
        var refreshExpires = DateTime.UtcNow.AddDays(GetRefreshTokenDays());

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiresAt = refreshExpires;
        await _userRepository.SaveChangesAsync(ct);

        var accessToken = GenerateAccessToken(user, accessExpires);
        return new AuthResponse(accessToken, refreshToken, accessExpires);
    }

    private string GenerateAccessToken(User user, DateTime expiresAt)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(GetSecret()));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var token = new JwtSecurityToken(
            issuer: GetIssuer(),
            audience: GetAudience(),
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var bytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes);
    }

    private string GetSecret() =>
        _configuration["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt:Secret is not set.");
    private string GetIssuer() => _configuration["Jwt:Issuer"] ?? "Diplom.API";
    private string GetAudience() => _configuration["Jwt:Audience"] ?? "Diplom.API";
    private int GetAccessTokenMinutes() => int.TryParse(_configuration["Jwt:AccessTokenMinutes"], out var m) ? m : 15;
    private int GetRefreshTokenDays() => int.TryParse(_configuration["Jwt:RefreshTokenDays"], out var d) ? d : 7;
}
