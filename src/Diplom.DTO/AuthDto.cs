namespace Diplom.DTO;

public record LoginRequest(string Username, string Password);

public record AuthResponse(string AccessToken, string RefreshToken, DateTime AccessTokenExpiresAt);

public record RefreshRequest(string RefreshToken);

public record CreateUserRequest(string Username, string Password, string Role);

public record UserDto(int Id, string Username, string Email, string Role, DateTime CreatedAt);
