using System.ComponentModel.DataAnnotations;

namespace JaviDesk.Application.Auth
{
    public record RegisterRequest(
        [Required, EmailAddress, MaxLength(256)] string Email,
        [Required, StringLength(256, MinimumLength = 12)] string Password,
        [Required, MaxLength(120)] string DisplayName);
    public record ForgotPasswordRequest([Required, EmailAddress, MaxLength(256)] string Email);
    public record ResetPasswordRequest(
        [Required, EmailAddress, MaxLength(256)] string Email,
        [Required, MaxLength(1024)] string Token,
        [Required, StringLength(256, MinimumLength = 12)] string NewPassword);
    public record ChangePasswordRequest(
        [Required] string CurrentPassword,
        [Required, StringLength(256, MinimumLength = 12)] string NewPassword);
    public record LoginRequest(string Email, string Password);
    public record RefreshRequest([Required, MaxLength(1024)] string RefreshToken);
    public record AuthResponse(string AccessToken, int ExpiresInMinutes, bool IsGuest, int MaxDevices,
        string? RefreshToken = null, DateTime? RefreshTokenExpiresUtc = null);
}
