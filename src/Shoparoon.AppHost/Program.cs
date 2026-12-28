namespace Shoparoon.AppHost;

internal static class Program
{
    public static void Main(string[] args)
    {
        var builder = DistributedApplication.CreateBuilder(args);

        var database = builder.AddPostgres("postgres")
            .WithDataVolume()
            .WithPgAdmin()
            .AddDatabase("shoparoon");

        var mail = builder.AddContainer("mailpit", "axllent/mailpit", "v1.35.1")
            .WithHttpEndpoint(targetPort: 8025, name: "inbox")
            .WithEndpoint(targetPort: 1025, name: "smtp");

        var server = builder.AddDotnetProject("server", "../Shoparoon.Server/Shoparoon.Server.csproj")
            .WithReference(database)
            .WithHttpHealthCheck("/health")
            .WaitFor(database)
            .WaitFor(mail)
            .WithEnvironment("Mail__Host", mail.GetEndpoint("smtp").Property(EndpointProperty.Host))
            .WithEnvironment("Mail__Port", mail.GetEndpoint("smtp").Property(EndpointProperty.Port))
            .WithEnvironment("Shoparoon__AdministratorEmail", "admin@shoparoon.test");
        _ = server.WithEnvironment("Shoparoon__Origin", server.GetEndpoint("https"));

        builder.Build().Run();
    }
}