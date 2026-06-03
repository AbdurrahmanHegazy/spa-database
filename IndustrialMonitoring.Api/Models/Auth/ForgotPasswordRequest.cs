namespace IndustrialMonitoring.Api.Models.Auth
{
    public class ForgotPasswordRequest
    {
        public string Email { get; set; }
            = string.Empty;

        public string Username { get; set; }
            = string.Empty;
    }
}