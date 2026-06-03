namespace IndustrialMonitoring.Api.Models.Auth
{
    public class VerifyResetTokenRequest
    {
        public string Token { get; set; }
            = string.Empty;
    }
}