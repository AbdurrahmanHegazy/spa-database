using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

using IndustrialMonitoring.Models;
using IndustrialMonitoring.Api.Models.DTO;

namespace IndustrialMonitoring.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(
            IAuthService authService
        )
        {
            _authService = authService;
        }

        // ========================================
        // LOGIN
        // ========================================

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] LoginRequest request
        )
        {
            var token =
                await _authService.Authenticate(
                    request.Username,
                    request.Password
                );

            if (token == null)
            {
                return Unauthorized(
                    new
                    {
                        error =
                            "Credenziali non valide"
                    }
                );
            }

            return Ok(token);
        }

        // ========================================
        // REFRESH
        // ========================================

        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(
            [FromBody] RefreshRequest request
        )
        {
            var token =
                await _authService.Refresh(
                    request.RefreshToken
                );

            if (token == null)
            {
                return Unauthorized();
            }

            return Ok(token);
        }

        // ========================================
        // REGISTER
        // ========================================

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register(
            [FromBody] LoginRequest request
        )
        {
            try
            {
                await _authService.Register(
                    request.Username,
                    request.Password,
                    "User"
                );

                return Ok();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(
                    new
                    {
                        error = ex.Message
                    }
                );
            }
        }

        // ========================================
        // CHANGE PASSWORD
        // ========================================

        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(
            [FromBody]
            ChangePasswordRequest request
        )
        {
            try
            {
                var username =
                    User.Identity?.Name;

                if (string.IsNullOrEmpty(username))
                {
                    return Unauthorized();
                }

                await _authService.ChangePassword(
                    username,
                    request.CurrentPassword,
                    request.NewPassword
                );

                return Ok();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(
                    new
                    {
                        error = ex.Message
                    }
                );
            }
        }

        // ========================================
        // FORGOT PASSWORD EMAIL
        // ========================================
        // ========================================
        // FORGOT PASSWORD EMAIL
        // ========================================

        [AllowAnonymous]
        [HttpPost("forgot-password-email")]
        public async Task<IActionResult>
     ForgotPasswordEmail(
         [FromBody]
    ForgotPasswordEmailRequest request
     )
        {
            await _authService
                .ForgotPasswordByEmail(
                    request.Email
                );

            return Ok(
                new
                {
                    message =
                        "Reset email inviata"
                }
            );
        }

        // ========================================
        // RESET PASSWORD
        // ========================================

        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult>
        ResetPassword(
            [FromBody]
            ResetPasswordRequest request
        )
        {
            try
            {
                await _authService
                    .ResetPassword(
                        request.Token,
                        request.NewPassword
                    );

                return Ok(
                    new
                    {
                        message =
                            "Password aggiornata"
                    }
                );
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(
                    new
                    {
                        error = ex.Message
                    }
                );
            }
        }

        // ========================================
        // VERIFY RESET TOKEN
        // ========================================

        [AllowAnonymous]
        [HttpPost("verify-reset-token")]
        public async Task<IActionResult>
        VerifyResetToken(
            [FromBody]
            VerifyResetTokenRequest request
        )
        {
            var valid =
                await _authService
                    .VerifyResetToken(
                        request.Token
                    );

            if (!valid)
            {
                return BadRequest(
                    new
                    {
                        error =
                            "Token non valido o scaduto"
                    }
                );
            }

            return Ok(
                new
                {
                    valid = true
                }
            );
        }
    }
}