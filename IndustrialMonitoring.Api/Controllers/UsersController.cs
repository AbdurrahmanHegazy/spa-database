using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace IndustrialMonitoring.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public UsersController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var connectionString =
            _configuration.GetConnectionString("Postgres")
            ?? _configuration.GetConnectionString("DefaultConnection");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT "Id", "Username", "Email", "Role", "IsActive"
            FROM "Users"
            ORDER BY "Id";
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        var users = new List<object>();

        while (await reader.ReadAsync())
        {
            users.Add(new
            {
                id = reader.GetInt32(0),
                username = reader.GetString(1),
                email = reader.GetString(2),
                role = reader.GetString(3),
                isActive = reader.GetBoolean(4)
            });
        }



        return Ok(users);
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        var connectionString =
            _configuration.GetConnectionString("Postgres")
            ?? _configuration.GetConnectionString("DefaultConnection");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = """
        INSERT INTO "Users" ("Username", "Email", "PasswordHash", "Role")
        VALUES (@username, @email, @passwordHash, @role);
        """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("username", request.Username);
        command.Parameters.AddWithValue("email", request.Email);
        command.Parameters.AddWithValue("passwordHash", passwordHash);
        command.Parameters.AddWithValue("role", request.Role);

        await command.ExecuteNonQueryAsync();

        return Ok();
    }

    public class CreateUserRequest
    {
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
        public string Role { get; set; } = "Operator";
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest request)
    {
        var connectionString =
            _configuration.GetConnectionString("Postgres")
            ?? _configuration.GetConnectionString("DefaultConnection");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        var passwordSql = string.IsNullOrWhiteSpace(request.Password)
            ? ""
            : @", ""PasswordHash"" = @passwordHash";

        var sql = $"""
        UPDATE "Users"
        SET "Username" = @username,
            "Email" = @email,
            "Role" = @role
            {passwordSql}
        WHERE "Id" = @id;
        """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("username", request.Username);
        command.Parameters.AddWithValue("email", request.Email);
        command.Parameters.AddWithValue("role", request.Role);

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            command.Parameters.AddWithValue("passwordHash", BCrypt.Net.BCrypt.HashPassword(request.Password));
        }

        await command.ExecuteNonQueryAsync();

        return Ok();
    }

    public class UpdateUserRequest
    {
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string Role { get; set; } = "Operator";
        public string? Password { get; set; }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var connectionString =
            _configuration.GetConnectionString("Postgres")
            ?? _configuration.GetConnectionString("DefaultConnection");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = """
        DELETE
        FROM "Users"
        WHERE "Id" = @id;
        """;

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);

        var rows =
            await command.ExecuteNonQueryAsync();

        if (rows == 0)
        {
            return NotFound();
        }

        return NoContent();
    }


}