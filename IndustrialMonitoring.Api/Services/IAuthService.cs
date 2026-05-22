using IndustrialMonitoring.Api.Models.DTO;

public interface IAuthService
{
    Task<TokenResponse?> Authenticate(string username, string password);
    Task Register(string username, string password, string role);
    Task<TokenResponse?> Refresh(string refreshToken);
    Task RevokeRefreshToken(string refreshToken, string? username = null);
    Task ChangePassword(string username, string currentPassword, string newPassword);

    Task ForgotPasswordByEmail(string email);

    Task ResetPassword(
        string token,
        string newPassword
    );

    Task<bool> VerifyResetToken(
    string token
);
}
