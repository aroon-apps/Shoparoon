using Basilisque.DataAccess.EntityFramework.Base.DependencyInjection;
using Basilisque.DataAccess.EntityFramework.Relational.Model;
using Microsoft.EntityFrameworkCore;
using Shoparoon.Core;

namespace Shoparoon.DataAccess.EntityFramework.Relational;

public sealed class ShoparoonDbContext(IDbProviderServiceProvider provider)
    : BaseDbContext<ShoparoonDbContext>(provider)
{
    public DbSet<RegistrationInvitation> Invitations => Set<RegistrationInvitation>();

    protected override string GetAppAreaPrefix() => "Shoparoon";

    protected override void OnAfterModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistrationInvitation>(entity =>
        {
            entity.ToTable("Shoparoon_RegistrationInvitations");
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.Property(x => x.TokenHash).HasMaxLength(64);
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => x.IsAdministrator).IsUnique().HasFilter("\"IsAdministrator\"");
        });
    }
}
