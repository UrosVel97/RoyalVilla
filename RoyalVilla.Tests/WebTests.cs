using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RoyalVillaWeb.Controllers;
using RoyalVIlla.DTO;
using Xunit;

namespace RoyalVilla.Tests;

public class WebTests
{
    [Fact]
    public async Task PublicCaseStudyIncludesTheSharePreviewWhenTheCatalogIsOffline()
    {
        using var factory = new WebFactory(() => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = factory.CreateBrowserClient();
        using var response = await client.GetAsync("/Home/Project");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var html = await response.Content.ReadAsStringAsync();
        var head = html.Split("</head>", 2)[0];
        Assert.Contains("property=\"og:url\" content=\"https://villa.urosvelickovic.dev/Home/Project\"", head);
        Assert.Contains("property=\"og:image\" content=\"https://", head);
        Assert.Contains("property=\"og:title\"", head);
        Assert.Contains("property=\"og:description\"", head);
        Assert.Contains("property=\"og:type\" content=\"website\"", head);
    }

    [Theory]
    [InlineData(HttpStatusCode.Conflict, "An account with this email address already exists.")]
    [InlineData(HttpStatusCode.InternalServerError, "Registration is unavailable.")]
    public async Task FailedRegistrationShowsErrorOnTheForm(HttpStatusCode status, string message)
    {
        using var factory = new WebFactory(() => new HttpResponseMessage(status)
        {
            Content = JsonContent.Create(ApiResponse<UserDTO>.Error((int)status, "Registration failed"))
        });
        using var client = factory.CreateBrowserClient();

        using var response = await client.PostAsync("/Auth/Register", RegistrationForm());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadAsStringAsync();
        Assert.Contains("Create your account", page);
        Assert.Contains(message, page);
        Assert.DoesNotContain("Registration successful!", page);
    }

    [Fact]
    public async Task SuccessfulRegistrationRedirectsAndConfirmsOnLoginPage()
    {
        var user = new UserDTO { Id = 1, Email = "guest@example.test" };
        using var factory = new WebFactory(() => new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = JsonContent.Create(ApiResponse<UserDTO>.CreatedAt(user, "Registered"))
        });
        using var client = factory.CreateBrowserClient();

        using var response = await client.PostAsync("/Auth/Register", RegistrationForm());
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Auth/Login", response.Headers.Location?.OriginalString);
        var loginPage = await client.GetStringAsync(response.Headers.Location);
        Assert.Contains("Registration successful!", loginPage);
    }

    [Fact]
    public async Task RejectedLoginShowsValidationErrorOnTheForm()
    {
        using var factory = new WebFactory(() => new HttpResponseMessage(HttpStatusCode.BadRequest));
        using var client = factory.CreateBrowserClient();
        using var response = await client.PostAsync("/Auth/Login", RegistrationForm());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Invalid email or password.", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/", false, "No villas available right now")]
    [InlineData("/Villa", true, "No villas to manage yet")]
    public async Task SuccessfulEmptyCatalogShowsEmptyState(string route, bool signedIn, string emptyMessage)
    {
        var emptyList = ApiResponse<VillaDTO[]>.Ok([], "Retrieved");
        using var factory = new WebFactory(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(emptyList)
        }, signedIn);
        using var client = factory.CreateBrowserClient();

        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(emptyMessage, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/", false)]
    [InlineData("/Villa", true)]
    public async Task CatalogOutageShowsUnavailableState(string route, bool signedIn)
    {
        // A proxy can return an HTTP error with HTML rather than an API envelope.
        using var factory = new WebFactory(() => new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent("Bad gateway")
        }, signedIn);
        using var client = factory.CreateBrowserClient();

        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var page = await response.Content.ReadAsStringAsync();
        Assert.Contains("villa catalog is temporarily unavailable", page);
        Assert.DoesNotContain("No villas", page);
    }

    [Fact]
    public async Task CatalogConnectionFailureShowsUnavailableState()
    {
        using var factory = new WebFactory(() => throw new HttpRequestException("Connection refused"));
        using var client = factory.CreateBrowserClient();

        using var response = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("villa catalog is temporarily unavailable", await response.Content.ReadAsStringAsync());
    }

    private static FormUrlEncodedContent RegistrationForm() => new(new Dictionary<string, string>
    {
        ["Name"] = "Guest",
        ["Email"] = "guest@example.test",
        ["Password"] = "sample-password"
    });

    private sealed class WebFactory(Func<HttpResponseMessage> apiResponse, bool signedIn = false)
        : WebApplicationFactory<HomeController>
    {
        public HttpClient CreateBrowserClient() => CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.AddHttpClient("RoyalVillaAPI")
                    .ConfigurePrimaryHttpMessageHandler(() => new StubApiHandler(apiResponse));
                if (signedIn)
                {
                    services.AddAuthentication(options => options.DefaultAuthenticateScheme = "Test")
                        .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("Test", _ => { });
                }
            });
        }
    }

    private sealed class StubApiHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(respond());
    }

    private sealed class TestAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1")], Scheme.Name);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
