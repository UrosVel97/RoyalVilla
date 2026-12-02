using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalVilla_API.Migrations;

public partial class HashUserPasswords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(name: "Password", table: "Users", newName: "PasswordHash");
        // Startup hashes every marked value before accepting requests, including passwords that resemble Identity hashes.
        migrationBuilder.Sql("""UPDATE "Users" SET "PasswordHash" = ':' || "PasswordHash" """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("Password hashing is irreversible. Restore a pre-migration backup to downgrade.");
    }
}
