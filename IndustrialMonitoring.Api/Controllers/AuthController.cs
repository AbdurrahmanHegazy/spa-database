using IndustrialMonitoring.Api.Models.DTO; 
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace IndustrialMonitoring.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public AuthController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return Unauthorized(new { error = "Credenziali non valide" });
        }

        var connectionString =
            _configuration.GetConnectionString("Postgres")
            ?? _configuration.GetConnectionString("DefaultConnection");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT "Username", "PasswordHash", "Role", "IsActive"
            FROM "Users"
            WHERE "Username" = @username OR "Email" = @username
            LIMIT 1;
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("username", request.Username);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return Unauthorized(new { error = "Credenziali non valide" });
        }

        var username = reader.GetString(0);
        var passwordHash = reader.GetString(1);
        var role = reader.GetString(2);
        var isActive = reader.GetBoolean(3);

        if (!isActive)
        {
            return Unauthorized(new { error = "Utente non attivo" });
        }

        var header = Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}"""))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

                var payloadJson = $$"""
        {
          "name": "{{username}}",
          "role": "{{role}}",
          "exp": {{DateTimeOffset.UtcNow.AddHours(8).ToUnixTimeSeconds()}}
        }
        """;

                var payload = Convert.ToBase64String(
                    System.Text.Encoding.UTF8.GetBytes(payloadJson))
                    .TrimEnd('=').Replace('+', '-').Replace('/', '_');

                var token = $"{header}.{payload}.demo-signature";

                return Ok(new
                {
                    accessToken = token,
                    username,
                    role
                });
    }
}