using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shoparoon.DataAccess.EntityFramework.Relational;

namespace Shoparoon.DataAccess.EntityFramework.PostgreSQL.Migrations;

[DbContext(typeof(ShoparoonDbContext))]
[Migration("20261228000300_ProductCatalog")]
public sealed class ProductCatalog : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.AddColumn<Guid>("CheckedBy", "Shoparoon_Items", nullable: true);
        _ = migrationBuilder.AddColumn<string>("ProductId", "Shoparoon_Items", maxLength: 80, nullable: true);
        _ = migrationBuilder.AddColumn<string>("Icon", "Shoparoon_Items", maxLength: 80, nullable: true);
        _ = migrationBuilder.CreateIndex("IX_Shoparoon_Items_CheckedBy", "Shoparoon_Items", "CheckedBy");
        _ = migrationBuilder.CreateTable("Shoparoon_Catalog", table => new
        {
            Id = table.Column<string>(maxLength: 80, nullable: false),
            English = table.Column<string[]>(nullable: false),
            German = table.Column<string[]>(nullable: false),
            Icon = table.Column<string>(maxLength: 80, nullable: false),
            Category = table.Column<int>(nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Shoparoon_Catalog", x => x.Id));
        _ = migrationBuilder.CreateTable("Shoparoon_PersonalProducts", table => new
        {
            UserId = table.Column<Guid>(nullable: false),
            Key = table.Column<string>(maxLength: 100, nullable: false),
            Name = table.Column<string>(maxLength: 100, nullable: false),
            ProductId = table.Column<string>(maxLength: 80, nullable: true),
            Icon = table.Column<string>(maxLength: 80, nullable: false),
            Category = table.Column<int>(nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Shoparoon_PersonalProducts", x => new { x.UserId, x.Key }));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.DropTable("Shoparoon_PersonalProducts");
        _ = migrationBuilder.DropTable("Shoparoon_Catalog");
        _ = migrationBuilder.DropIndex("IX_Shoparoon_Items_CheckedBy", "Shoparoon_Items");
        _ = migrationBuilder.DropColumn("CheckedBy", "Shoparoon_Items");
        _ = migrationBuilder.DropColumn("ProductId", "Shoparoon_Items");
        _ = migrationBuilder.DropColumn("Icon", "Shoparoon_Items");
    }
}