using System.Security.Cryptography.X509Certificates;
using Basilisque.Base.Auth.DataAccess.EntityFramework.Relational;
using Basilisque.Base.Auth.Server.Extensions;
using Basilisque.DataAccess.EntityFramework.Base.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shoparoon.DataAccess.EntityFramework.PostgreSQL;
using Shoparoon.DataAccess.EntityFramework.Relational;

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
        builder.Services.AddBaseAuthServer(options =>
        {
            options.Issuer = new Uri(configuration["Shoparoon:Origin"]!);
            options.Audience = "shoparoon";
            options.EnableClientCredentials = false;
        }, options =>
        {
            if (builder.Environment.IsDevelopment())
            {
                options.AddEphemeralSigningKey().AddEphemeralEncryptionKey();
                return;
            }

            options.AddSigningCertificate(LoadCertificate("Signing"));
            options.AddEncryptionCertificate(LoadCertificate("Encryption"));
        });
        builder.Services.AddBaseAuthLocalUsers(options =>
        {
            options.SignIn.RequireConfirmedEmail = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireDigit = false;
        }).AddBaseAuthRelationalUserStore();

        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme);
        builder.Services.AddAuthorizationBuilder().AddPolicy("Administrator", policy =>
            policy.RequireAuthenticatedUser().RequireClaim("shoparoon:administrator", "true"));
        builder.Services.ConfigureApplicationCookie(options =>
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
        builder.Services.AddAntiforgery(options => options.HeaderName = "X-XSRF-TOKEN");
        builder.Services.AddScoped<Invitations>();
        builder.Services.AddLocalization();
        builder.Services.AddHealthChecks();

        var app = builder.Build();
        app.UseRequestLocalization(options => options.SetDefaultCulture("en")
            .AddSupportedCultures("en", "de").AddSupportedUICultures("en", "de"));
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHealthChecks("/health");
        app.MapAccounts();

        var web = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
        app.MapGet("/", () => Results.Redirect(
            System.Globalization.CultureInfo.CurrentUICulture.Name == "de" ? "/de/" : "/en/"));
        foreach (var language in new[] { "en", "de" })
            app.MapGet($"/{language}/", () => Results.File(Path.Combine(web, language, "index.html"), "text/html"));

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            foreach (var initializer in services.GetServices<IDbInitializer>())
                initializer.MigrateDatabase();
            await services.GetRequiredService<ShoparoonDbContext>().Database.MigrateAsync();
            await services.GetRequiredService<Invitations>().InitializeAsync();
        }
        await app.RunAsync();

        X509Certificate2 LoadCertificate(string purpose) =>
            X509CertificateLoader.LoadPkcs12FromFile(
                configuration[$"Auth:{purpose}:Path"] ?? throw new InvalidOperationException($"Missing {purpose} certificate."),
                configuration[$"Auth:{purpose}:Password"]);
    }
}
