using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Repository.Migrations;

/// <inheritdoc />
public partial class _20261227220912_UppercaseUserRoles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""UPDATE "Users" SET "Role" = upper("Role");""");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""UPDATE "Users" SET "Role" = initcap("Role");""");
    }
}
