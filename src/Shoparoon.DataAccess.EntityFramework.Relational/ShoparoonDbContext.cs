using Basilisque.DataAccess.EntityFramework.Base.DependencyInjection;
using Basilisque.DataAccess.EntityFramework.Relational.Model;
using Microsoft.EntityFrameworkCore;
using Shoparoon.Core;

namespace Shoparoon.DataAccess.EntityFramework.Relational;

public sealed class ShoparoonDbContext : BaseDbContext<ShoparoonDbContext>
{
    public ShoparoonDbContext(IDbProviderServiceProvider provider) : base(provider)
    {
    }

    public DbSet<RegistrationInvitation> Invitations => Set<RegistrationInvitation>();

    protected override string GetAppAreaPrefix()
    {
        return "Shoparoon";
    }

    protected override void OnAfterModelCreating(ModelBuilder modelBuilder)
    {
        _ = modelBuilder.Entity<RegistrationInvitation>(entity =>
        {
            _ = entity.ToTable("Shoparoon_RegistrationInvitations");
            _ = entity.Property(x => x.Email).HasMaxLength(256);
            _ = entity.Property(x => x.TokenHash).HasMaxLength(64);
            _ = entity.HasIndex(x => x.TokenHash).IsUnique();
            _ = entity.HasIndex(x => x.IsAdministrator).IsUnique().HasFilter("\"IsAdministrator\"");
        });
    }
}