using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Npgsql;
using RoyalVilla_API.Controllers;
using RoyalVilla_API.Data;
using RoyalVilla_API.Models;
using RoyalVIlla.DTO;
using Xunit;

namespace RoyalVilla.Tests;

public sealed class ApiFixture : WebApplicationFactory<AuthController>, IAsyncLifetime
{
    private readonly string _databaseName = $"royalvilla_test_{Guid.NewGuid():N}";
    private readonly string _jwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    private readonly string _maintenanceConnection = Environment.GetEnvironmentVariable("ROYALVILLA_TEST_POSTGRES")
        ?? throw new InvalidOperationException("Set ROYALVILLA_TEST_POSTGRES to a PostgreSQL connection with permission to create test databases.");
    private string _connectionString = "";

    public const string AdminEmail = "catalog-admin@example.test";
    public const string CustomerEmail = "customer@example.test";
    public string CustomerPassword { get; } = Guid.NewGuid().ToString("N");
    // A valid Identity hash can itself be the literal password of a pre-migration account.
    public string LegacyPassword { get; } = new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString("N"));

    public async Task InitializeAsync()
    {
        await using var connection = new NpgsqlConnection(_maintenanceConnection);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE {_databaseName}", connection);
        await create.ExecuteNonQueryAsync();
        _connectionString = new NpgsqlConnectionStringBuilder(_maintenanceConnection)
        {
            Database = _databaseName,
            Pooling = false
        }.ConnectionString;

        // Start with a real pre-upgrade database, then let the application run its normal startup.
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(_connectionString).Options;
        await using var database = new ApplicationDbContext(options);
        await database.Database.MigrateAsync("20260806124435_InitialPostgreSql");
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Users" ("Email", "Name", "Password", "Role", "CreatedDate", "UpdatedDate")
            VALUES ({AdminEmail}, 'Catalog admin', {LegacyPassword}, 'Admin', now(), now())
            """);

        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/register", new RegistrationRequestDTO
        {
            Email = CustomerEmail,
            Name = "Customer",
            Password = CustomerPassword
        });
        response.EnsureSuccessStatusCode();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing");

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = _connectionString,
            ["JwtSettings:Secret"] = _jwtKey
        }));
        return base.CreateHost(builder);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        if (_connectionString.Length == 0)
            return;

        await using var connection = new NpgsqlConnection(_maintenanceConnection);
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {_databaseName} WITH (FORCE)", connection);
        await drop.ExecuteNonQueryAsync();
    }
}
