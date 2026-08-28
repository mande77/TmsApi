using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using TmsApi.Api;
using TmsApi.Infrastructure.Persistence;

namespace TmsApi.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    // Stable name so all requests within one factory share the same DB
    private readonly string _dbName = "TmsTestDb_" + Guid.NewGuid();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Supply all required configuration so startup guards pass
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"]           = "ThisIsASecretKeyForTestingPurposesOnly123456!",
                ["Jwt:Secret"]        = "ThisIsASecretKeyForTestingPurposesOnly123456!",
                ["Jwt:Issuer"]        = "TmsTestIssuer",
                ["Jwt:Audience"]      = "TmsTestAudience",
                ["Jwt:ExpiryMinutes"] = "15",
                ["ConnectionStrings:TmsDatabase"] =
                    "Host=localhost;Database=TmsTestDb;Username=test;Password=test"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove ALL descriptors related to the EF Core database provider
            // This includes DbContextOptions, IDbContextOptionsConfiguration,
            // and any provider-specific services registered by UseNpgsql
            var toRemove = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<TmsDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    (d.ServiceType.FullName?.Contains("IDbContextOptionsConfiguration") == true) ||
                    (d.ImplementationType?.Namespace?.Contains("Npgsql") == true) ||
                    (d.ImplementationType?.FullName?.Contains("Npgsql") == true))
                .ToList();

            foreach (var descriptor in toRemove)
                services.Remove(descriptor);

            // Register fresh InMemory DbContext — stable name per factory instance
            services.AddDbContext<TmsDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));

            // Replace authentication with a test scheme that auto-authenticates
            // as an Admin so [Authorize(Roles = "Admin,Instructor")] passes
            services.RemoveAll<IAuthenticationSchemeProvider>();
            services.AddAuthentication("Test")
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });

            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme    = "Test";
            });
        });
    }
}

// ── Test authentication handler ──────────────────────────────────────────────
internal sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "test-admin-id"),
            new Claim(ClaimTypes.Name,           "Test Admin"),
            new Claim(ClaimTypes.Email,          "admin@test.com"),
            new Claim(ClaimTypes.Role,           "Admin"),
        };

        var identity  = new ClaimsIdentity(claims, "Test");
        var principal = new ClaimsPrincipal(identity);
        var ticket    = new AuthenticationTicket(principal, "Test");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
