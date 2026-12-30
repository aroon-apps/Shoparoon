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
    public DbSet<ShoppingList> Lists => Set<ShoppingList>();
    public DbSet<CatalogProduct> Catalog => Set<CatalogProduct>();
    public DbSet<PersonalProduct> PersonalProducts => Set<PersonalProduct>();
    public DbSet<ShoppingItem> Items => Set<ShoppingItem>();
    public DbSet<ListMember> Members => Set<ListMember>();
    public DbSet<AppliedChange> Changes => Set<AppliedChange>();

    protected override string GetAppAreaPrefix()
    {
        return "Shoparoon";
    }

    protected override void OnAfterModelCreating(ModelBuilder modelBuilder)
    {
        _ = modelBuilder.Entity<ShoppingList>(entity =>
        {
            _ = entity.ToTable("Shoparoon_Lists");
            _ = entity.Property(x => x.Name).HasMaxLength(80);
            _ = entity.Property(x => x.CategoryOrder).HasMaxLength(5);
            _ = entity.HasIndex(x => x.OwnerId);
            _ = entity.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ListId);
            _ = entity.HasMany(x => x.Members).WithOne().HasForeignKey(x => x.ListId);
        });
        _ = modelBuilder.Entity<ShoppingItem>(entity =>
        {
            _ = entity.Property(x => x.Icon).HasMaxLength(80);
            _ = entity.Property(x => x.ProductId).HasMaxLength(80);
            _ = entity.HasIndex(x => x.CheckedBy);
            _ = entity.ToTable("Shoparoon_Items");
            _ = entity.Property(x => x.Name).HasMaxLength(100);
            _ = entity.Property(x => x.Amount).HasMaxLength(40);
            _ = entity.Property(x => x.Note).HasMaxLength(250);
            _ = entity.Property(x => x.Status).HasMaxLength(10);
            _ = entity.Property(x => x.Revision).IsConcurrencyToken();
        });
        _ = modelBuilder.Entity<ListMember>(entity =>
        {
            _ = entity.ToTable("Shoparoon_Members");
            _ = entity.HasKey(x => new { x.ListId, x.Email });
            _ = entity.Property(x => x.Email).HasMaxLength(256);
            _ = entity.Property(x => x.InvitationHash).HasMaxLength(64).IsConcurrencyToken();
            _ = entity.HasIndex(x => x.InvitationHash).IsUnique();
            _ = entity.HasIndex(x => x.UserId);
        });
        _ = modelBuilder.Entity<CatalogProduct>(entity =>
        {
            _ = entity.ToTable("Shoparoon_Catalog");
            _ = entity.Property(x => x.Id).HasMaxLength(80);
            _ = entity.Property(x => x.Icon).HasMaxLength(80);
        });
        _ = modelBuilder.Entity<PersonalProduct>(entity =>
        {
            _ = entity.ToTable("Shoparoon_PersonalProducts");
            _ = entity.HasKey(x => new { x.UserId, x.Key });
            _ = entity.Property(x => x.Key).HasMaxLength(100);
            _ = entity.Property(x => x.Name).HasMaxLength(100);
            _ = entity.Property(x => x.Icon).HasMaxLength(80);
            _ = entity.Property(x => x.ProductId).HasMaxLength(80);
        });
        _ = modelBuilder.Entity<AppliedChange>(entity =>
        {
            _ = entity.ToTable("Shoparoon_Changes");
            _ = entity.HasKey(x => new { x.UserId, x.Id });
        });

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