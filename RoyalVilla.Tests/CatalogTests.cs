using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RoyalVilla_API.Data;
using RoyalVilla_API.Models;
using RoyalVIlla.DTO;
using Xunit;

namespace RoyalVilla.Tests;

public sealed class CatalogTests(ApiFixture app) : IClassFixture<ApiFixture>
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public async Task CatalogReadsArePublicAndWritesRequireAnAdministrator(int version, bool signedIn)
    {
        using var client = app.CreateClient();
        if (signedIn)
            await SignInAsync(client, ApiFixture.CustomerEmail, app.CustomerPassword);

        var expected = signedIn ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized;
        foreach (var resource in new[] { "villa", "amenities" })
        {
            var path = $"/api/v{version}/{resource}";
            using var list = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, list.StatusCode);
            foreach (var method in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
            {
                using var request = new HttpRequestMessage(method, method == HttpMethod.Post ? path : $"{path}/1");
                using var response = await client.SendAsync(request);
                Assert.Equal(expected, response.StatusCode);
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task AdministratorCanManageVillasAndAmenities(int version)
    {
        using var client = app.CreateClient();
        await SignInAsync(client, ApiFixture.AdminEmail, app.LegacyPassword);
        var villas = $"/api/v{version}/villa";
        var amenities = $"/api/v{version}/amenities";

        using var villaResponse = await client.PostAsJsonAsync(villas, new VillaCreateDTO { Name = $"Villa v{version}" });
        Assert.Equal(HttpStatusCode.Created, villaResponse.StatusCode);
        var villa = (await villaResponse.Content.ReadFromJsonAsync<ApiResponse<VillaDTO>>())!.Data;
        using var updateVilla = await client.PutAsJsonAsync($"{villas}/{villa.Id}", new VillaUpdateDTO
        {
            Id = villa.Id, Name = $"Updated villa v{version}"
        });
        updateVilla.EnsureSuccessStatusCode();

        using var amenityResponse = await client.PostAsJsonAsync(amenities, new VillaAmenitiesCreateDTO
        {
            Name = $"Terrace v{version}", VillaId = villa.Id
        });
        Assert.Equal(HttpStatusCode.Created, amenityResponse.StatusCode);
        var amenity = (await amenityResponse.Content.ReadFromJsonAsync<ApiResponse<VillaAmenitiesDTO>>())!.Data;
        using var updateAmenity = await client.PutAsJsonAsync($"{amenities}/{amenity.Id}", new VillaAmenitiesUpdateDTO
        {
            Name = $"Garden v{version}", VillaId = villa.Id
        });
        updateAmenity.EnsureSuccessStatusCode();
        using var removeAmenity = await client.DeleteAsync($"{amenities}/{amenity.Id}");
        removeAmenity.EnsureSuccessStatusCode();
        using var removeVilla = await client.DeleteAsync($"{villas}/{villa.Id}");
        removeVilla.EnsureSuccessStatusCode();

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.False(await db.Villas.AnyAsync(v => v.Id == villa.Id));
        Assert.False(await db.VillaAmenities.AnyAsync(a => a.Id == amenity.Id));
    }

    [Fact]
    public async Task NewAndMigratedAccountsUseHashedPasswordsAndKeepTheirExpectedRoles()
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var admin = await db.Users.SingleAsync(u => u.Email == ApiFixture.AdminEmail);
        var customer = await db.Users.SingleAsync(u => u.Email == ApiFixture.CustomerEmail);
        Assert.Equal("Admin", admin.Role);
        Assert.Equal("Customer", customer.Role);
        Assert.NotEqual(app.LegacyPassword, admin.PasswordHash);
        Assert.NotEqual(app.CustomerPassword, customer.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(admin, admin.PasswordHash, app.LegacyPassword));
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(customer, customer.PasswordHash, app.CustomerPassword));

        using var client = app.CreateClient();
        using var invalid = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDTO
        {
            Email = ApiFixture.CustomerEmail, Password = "incorrect"
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var duplicate = await client.PostAsJsonAsync("/api/auth/register", new RegistrationRequestDTO
        {
            Email = ApiFixture.CustomerEmail, Name = "Another customer", Password = app.CustomerPassword
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task ClientRoleFromAnOlderRegistrationFormIsIgnored()
    {
        using var client = app.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            Email = "older-client@example.test",
            Name = "Older client",
            Password = app.CustomerPassword,
            Role = "Unrecognized"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var registration = await response.Content.ReadFromJsonAsync<ApiResponse<UserDTO>>();
        Assert.Equal("Customer", registration!.Data.Role);
    }

    [Fact]
    public async Task ReadinessIsIndependentOfCatalogContents()
    {
        using var scope = app.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await database.Villas.ExecuteDeleteAsync();
        using var client = app.CreateClient();
        using var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDTO { Email = email, Password = password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponseDTO>>();
        Assert.False(string.IsNullOrEmpty(login?.Data.Token));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Data.Token);
    }
}
