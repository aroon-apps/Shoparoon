using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shoparoon.DataAccess.EntityFramework.Relational;

namespace Shoparoon.DataAccess.EntityFramework.PostgreSQL.Migrations;

[DbContext(typeof(ShoparoonDbContext))]
[Migration("20261228000100_InitialRegistration")]
public sealed class InitialRegistration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.CreateTable(
            name: "Shoparoon_RegistrationInvitations",
            columns: table => new
            {
                Id = table.Column<Guid>(nullable: false),
                Email = table.Column<string>(maxLength: 256, nullable: false),
                TokenHash = table.Column<string>(maxLength: 64, nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(nullable: false),
                IsAdministrator = table.Column<bool>(nullable: false),
                AcceptedBy = table.Column<Guid>(nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_Shoparoon_RegistrationInvitations", x => x.Id));

        _ = migrationBuilder.CreateIndex("IX_Shoparoon_RegistrationInvitations_TokenHash",
            "Shoparoon_RegistrationInvitations", "TokenHash", unique: true);
        _ = migrationBuilder.CreateIndex("IX_Shoparoon_RegistrationInvitations_Administrator",
            "Shoparoon_RegistrationInvitations", "IsAdministrator", unique: true, filter: "\"IsAdministrator\"");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.DropTable("Shoparoon_RegistrationInvitations");
    }
}