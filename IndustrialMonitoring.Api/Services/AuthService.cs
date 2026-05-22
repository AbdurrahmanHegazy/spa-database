using BCrypt.Net;
using IndustrialMonitoring.Data;
using IndustrialMonitoring.Models;
using IndustrialMonitoring.Api.Models.DTO;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace IndustrialMonitoring.Api.Services
{
    public class AuthService : IAuthService
    {
        private readonly ApplicationDBContext _context;

        // ✅ AGGIUNTO JWT SERVICE
        private readonly JwtService _jwtService;
        private readonly ILogger<AuthService> _logger;
        private readonly EmailService _emailService;


        // ========================================
        // COSTRUTTORE
        // ========================================

        public AuthService(
            ApplicationDBContext context,

            // ✅ AGGIUNTO
            JwtService jwtService,
            ILogger<AuthService> logger,
EmailService emailService
        )
        {
            _context = context;

            // ✅ AGGIUNTO
            _jwtService = jwtService;
            _logger = logger;
            _emailService = emailService;
        }
        // ========================================
        // LOGIN / AUTH
        // ========================================

        public async Task<TokenResponse?> Authenticate(
            string username,
            string password
        )
        {
            // Cerca utente nel DB
            var user = await _context.Users
                .FirstOrDefaultAsync(u =>
                    u.Username == username);

            // Utente non trovato
            if (user == null)
            {
                return null;
            }

            // ========================================
            // VERIFICA PASSWORD
            // ========================================

            bool passwordValid =
                BCrypt.Net.BCrypt.Verify(
                    password,
                    user.PasswordHash
                );

            if (!passwordValid)
            {

                _logger.LogWarning(
    "Failed login attempt for user {Username}",
    username
);
                return null;
            }

            // ========================================
            // GENERAZIONE JWT
            // ========================================

            var access =
         _jwtService.GenerateAccessToken(
             user.Username,
             user.Role
         );
            var refresh =
       _jwtService.GenerateRefreshToken();
            var refreshToken = new RefreshToken
            {  
                Token = refresh,
                Expires = DateTime.UtcNow.AddDays(7),
                UserId = user.Id
            };

            _context.RefreshTokens.RemoveRange(
    user.RefreshTokens
);

            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync();

            return new TokenResponse
            {
                AccessToken = access,
                RefreshToken = refresh,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            };
        }

        public async Task<TokenResponse?> Refresh(string refreshToken)
        {
            var token = await _context.RefreshTokens
                .FirstOrDefaultAsync(t => t.Token == refreshToken);

            if (token == null || token.Expires <= DateTime.UtcNow)
                return null;

            var user = await _context.Users.FindAsync(token.UserId);
            if (user == null)
                return null;

            var access = _jwtService.GenerateAccessToken(user.Username);
            var newRefresh = _jwtService.GenerateRefreshToken();

            token.Token = newRefresh;
            token.Expires = DateTime.UtcNow.AddDays(7);
            await _context.SaveChangesAsync();

            return new TokenResponse
            {
                AccessToken = access,
                RefreshToken = newRefresh,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            };
        }

        public async Task RevokeRefreshToken(string refreshToken, string? username = null)
        {
            RefreshToken? token = null;

            if (!string.IsNullOrEmpty(username))
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                if (user != null)
                {
                    token = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken && t.UserId == user.Id);
                }
            }
            else
            {
                token = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken);
            }

            if (token != null)
            {
                _context.RefreshTokens.Remove(token);
                await _context.SaveChangesAsync();
            }
        }

        public async Task ChangePassword(string username, string currentPassword, string newPassword)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null)
                throw new InvalidOperationException("User not found");

            if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
                throw new InvalidOperationException("Current password is incorrect");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await _context.SaveChangesAsync();
        }

        public async Task Register(string username, string password, string role)
        {
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("username");

            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("password");

            var existing = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (existing != null)
            {
                _logger.LogWarning("Attempt to register user that already exists: {Username}", username);
                throw new InvalidOperationException("User already exists");
            }

            var user = new User
            {
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = role ?? string.Empty
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

        }

        public async Task ForgotPasswordByEmail(
    string email
)
        {
            var user =
                await _context.Users
                    .FirstOrDefaultAsync(
                        u => u.Email == email
                    );

            if (user == null)
                return;

            var resetToken =
                GenerateSecureResetToken();

            user.PasswordResetToken =
                resetToken;

            user.PasswordResetTokenExpiry =
                DateTime.UtcNow.AddMinutes(15);

            await _context.SaveChangesAsync();

            var resetLink =
    $"http://localhost:5173/reset-password?token={resetToken}";
            await _emailService
                .SendPasswordResetEmail(
                    user.Email,
                    resetLink
                );
        }

        private string GenerateSecureResetToken()
        {
            var bytes = new byte[64];

            using var rng =
                RandomNumberGenerator.Create();

            rng.GetBytes(bytes);

            return Convert.ToHexString(bytes);
        }

        public async Task ResetPassword(
    string token,
    string newPassword
)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(
                    u =>
                        u.PasswordResetToken ==
                        token
                );

            if (user == null)
                throw new InvalidOperationException(
                    "Invalid token"
                );

            if (
       user.PasswordResetTokenExpiry == null
       ||
       user.PasswordResetTokenExpiry
           < DateTime.UtcNow
   )
                {
                throw new InvalidOperationException(
                    "Expired token"
                );
            }
            if (!IsPasswordStrong(newPassword))
            {
                throw new InvalidOperationException(
                    "Password non sicura"
                );
            }

            user.PasswordHash =
                BCrypt.Net.BCrypt.HashPassword(
                    newPassword
                );

            user.PasswordResetToken =
                null;

            user.PasswordResetTokenExpiry =
                null;

            _context.RefreshTokens.RemoveRange(
                user.RefreshTokens
            );


            await _context.SaveChangesAsync();
        }

        private bool IsPasswordStrong(
    string password
)
        {
            if (password.Length < 8)
                return false;

            bool hasUpper =
                password.Any(char.IsUpper);

            bool hasLower =
                password.Any(char.IsLower);

            bool hasNumber =
                password.Any(char.IsDigit);

            bool hasSpecial =
                password.Any(ch =>
                    !char.IsLetterOrDigit(ch)
                );

            return
                hasUpper &&
                hasLower &&
                hasNumber &&
                hasSpecial;
        }

        public async Task<bool>
VerifyResetToken(
    string token
)
        {
            var user =
                await _context.Users
                    .FirstOrDefaultAsync(
                        u =>
                            u.PasswordResetToken ==
                            token
                    );

            if (user == null)
            {
                return false;
            }

            if (
                user.PasswordResetTokenExpiry == null
                ||
                user.PasswordResetTokenExpiry
                    < DateTime.UtcNow
            )
            {
                return false;
            }

            return true;
        }
        }
    }