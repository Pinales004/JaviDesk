namespace JaviDesk.Application.Auth
{
    public record RegisterRequest(string Email, string Password, string DisplayName);
    public record LoginRequest(string Email, string Password);
    public record AuthResponse(string AccessToken, int ExpiresInMinutes, bool IsGuest, int MaxDevices);
}
