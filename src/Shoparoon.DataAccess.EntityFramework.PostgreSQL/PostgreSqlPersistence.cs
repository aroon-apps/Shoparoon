using Basilisque.Base.Auth.DataAccess.EntityFramework.Relational;
using Basilisque.DataAccess.EntityFramework.Base.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Shoparoon.DataAccess.EntityFramework.Base;
using Shoparoon.DataAccess.EntityFramework.Relational;

namespace Shoparoon.DataAccess.EntityFramework.PostgreSQL;

public static class PostgreSqlPersistence
{
    public static void AddShoparoonPostgreSql(this IServiceCollection services)
    {
        Basilisque.Base.Auth.DataAccess.EntityFramework.PostgreSQL.IServiceCollectionExtensions.RegisterServices(services);
        services.AddBaseAuthRelationalPersistence();
        services.AddMigrationAssembly<ShoparoonDbContext>("PostgreSQL", typeof(PostgreSqlPersistence).Assembly);
        services.AddDbContext<ShoparoonDbContext>();
        services.AddScoped<IRegistrationStore, RegistrationStore>();
    }
}
