using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shoparoon.DataAccess.EntityFramework.Relational;

namespace Shoparoon.DataAccess.EntityFramework.PostgreSQL.Migrations;

[DbContext(typeof(ShoparoonDbContext))]
[Migration("20261228000200_ShoppingLists")]
public sealed class ShoppingLists : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.CreateTable("Shoparoon_Lists", table => new
        {
            Id = table.Column<Guid>(nullable: false),
            OwnerId = table.Column<Guid>(nullable: false),
            Name = table.Column<string>(maxLength: 80, nullable: false),
            Archived = table.Column<bool>(nullable: false),
            Grouped = table.Column<bool>(nullable: false),
            CategoryOrder = table.Column<string>(maxLength: 5, nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Shoparoon_Lists", x => x.Id));
        _ = migrationBuilder.CreateIndex("IX_Shoparoon_Lists_OwnerId", "Shoparoon_Lists", "OwnerId");

        _ = migrationBuilder.CreateTable("Shoparoon_Items", table => new
        {
            Id = table.Column<Guid>(nullable: false),
            ListId = table.Column<Guid>(nullable: false),
            Name = table.Column<string>(maxLength: 100, nullable: false),
            Amount = table.Column<string>(maxLength: 40, nullable: false),
            Note = table.Column<string>(maxLength: 250, nullable: false),
            Category = table.Column<int>(nullable: false),
            Status = table.Column<string>(maxLength: 10, nullable: false),
            Revision = table.Column<int>(nullable: false),
            CreatedAt = table.Column<DateTimeOffset>(nullable: false),
            PurchasedAt = table.Column<DateTimeOffset>(nullable: true)
        }, constraints: table =>
        {
            _ = table.PrimaryKey("PK_Shoparoon_Items", x => x.Id);
            _ = table.ForeignKey("FK_Shoparoon_Items_Lists", x => x.ListId, "Shoparoon_Lists", "Id", onDelete: ReferentialAction.Cascade);
        });
        _ = migrationBuilder.CreateIndex("IX_Shoparoon_Items_ListId", "Shoparoon_Items", "ListId");

        _ = migrationBuilder.CreateTable("Shoparoon_Members", table => new
        {
            ListId = table.Column<Guid>(nullable: false),
            Email = table.Column<string>(maxLength: 256, nullable: false),
            UserId = table.Column<Guid>(nullable: true),
            CanEdit = table.Column<bool>(nullable: false),
            InvitationHash = table.Column<string>(maxLength: 64, nullable: true),
            ExpiresAt = table.Column<DateTimeOffset>(nullable: true)
        }, constraints: table =>
        {
            _ = table.PrimaryKey("PK_Shoparoon_Members", x => new { x.ListId, x.Email });
            _ = table.ForeignKey("FK_Shoparoon_Members_Lists", x => x.ListId, "Shoparoon_Lists", "Id", onDelete: ReferentialAction.Cascade);
        });
        _ = migrationBuilder.CreateIndex("IX_Shoparoon_Members_UserId", "Shoparoon_Members", "UserId");
        _ = migrationBuilder.CreateIndex("IX_Shoparoon_Members_InvitationHash", "Shoparoon_Members", "InvitationHash", unique: true);

        _ = migrationBuilder.CreateTable("Shoparoon_Changes", table => new
        {
            UserId = table.Column<Guid>(nullable: false),
            Id = table.Column<Guid>(nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Shoparoon_Changes", x => new { x.UserId, x.Id }));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.DropTable("Shoparoon_Changes");
        _ = migrationBuilder.DropTable("Shoparoon_Members");
        _ = migrationBuilder.DropTable("Shoparoon_Items");
        _ = migrationBuilder.DropTable("Shoparoon_Lists");
    }
}