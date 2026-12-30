using Basilisque.Base.Auth.DataAccess.EntityFramework.Relational;
using Basilisque.Base.Auth.Server.Extensions;
using Basilisque.DataAccess.EntityFramework.Base.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shoparoon.DataAccess.EntityFramework.PostgreSQL;
using Shoparoon.DataAccess.EntityFramework.Relational;
using System.Security.Cryptography.X509Certificates;

namespace Shoparoon.Server;

internal static class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var configuration = builder.Configuration;
        configuration["Database:Provider"] = "PostgreSQL";
        configuration["Database:ConnectionStrings:PostgreSQL:ConnectionString"] =
            configuration.GetConnectionString("shoparoon") ?? throw new InvalidOperationException("Missing shoparoon connection string.");

        builder.Services.AddShoparoonPostgreSql();
        _ = builder.Services.AddBaseAuthServer(options =>
        {
            options.Issuer = new Uri(configuration["Shoparoon:Origin"]!);
            options.Audience = "shoparoon";
            options.EnableClientCredentials = false;
        }, options =>
        {
            if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
            {
                _ = options.AddEphemeralSigningKey().AddEphemeralEncryptionKey();
                return;
            }

            _ = options.AddSigningCertificate(loadCertificate(configuration, "Signing"));
            _ = options.AddEncryptionCertificate(loadCertificate(configuration, "Encryption"));
        });
        _ = builder.Services.AddBaseAuthLocalUsers(options =>
        {
            options.SignIn.RequireConfirmedEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireDigit = false;
        }).AddBaseAuthRelationalUserStore();

        _ = builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme);
        _ = builder.Services.AddAuthorizationBuilder().AddPolicy("Administrator", policy =>
            policy.RequireAuthenticatedUser().RequireClaim("shoparoon:administrator", "true"));
        _ = builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-Shoparoon";
            options.Cookie.Path = "/";
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
        });
        _ = builder.Services.AddAntiforgery(options => options.HeaderName = "X-XSRF-TOKEN");
        _ = builder.Services.AddScoped<Invitations>();
        _ = builder.Services.AddLocalization();
        _ = builder.Services.AddHealthChecks();
        if (builder.Environment.IsEnvironment("Testing"))
        {
            _ = builder.Services.AddDataProtection()
                .PersistKeysToFileSystem(new DirectoryInfo("/app/keys"))
                .SetApplicationName("Shoparoon.Test");
        }

        var app = builder.Build();
        _ = app.UseRequestLocalization(options => options.SetDefaultCulture("en")
            .AddSupportedCultures("en", "de").AddSupportedUICultures("en", "de"));
        _ = app.UseStaticFiles();
        _ = app.UseAuthentication();
        _ = app.UseAuthorization();
        _ = app.MapHealthChecks("/health");
        app.MapAccounts();
        app.MapShoppingLists();

        var web = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
        _ = app.MapGet("/", () => Results.Redirect(
            System.Globalization.CultureInfo.CurrentUICulture.Name == "de" ? "/de/" : "/en/"));
        foreach (var language in new[] { "en", "de" })
            _ = app.MapGet($"/{language}/", () => Results.File(Path.Combine(web, language, "index.html"), "text/html"));

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            foreach (var initializer in services.GetServices<IDbInitializer>())
                initializer.MigrateDatabase();
            var database = services.GetRequiredService<ShoparoonDbContext>();
            await database.Database.MigrateAsync();
            await ProductCatalog.SeedAsync(database);
            await services.GetRequiredService<Invitations>().InitializeAsync();
        }
        await app.RunAsync();
    }

    private static X509Certificate2 loadCertificate(ConfigurationManager configuration, string purpose)
    {
        return X509CertificateLoader.LoadPkcs12FromFile(
            configuration[$"Auth:{purpose}:Path"] ?? throw new InvalidOperationException($"Missing {purpose} certificate."),
            configuration[$"Auth:{purpose}:Password"]);
    }
}