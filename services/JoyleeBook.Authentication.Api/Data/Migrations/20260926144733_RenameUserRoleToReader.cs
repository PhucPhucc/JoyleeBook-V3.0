using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Authentication.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameUserRoleToReader : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE [UserAccounts] SET [Role] = N'Reader' WHERE [Role] = N'User';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserAccounts_Role",
                table: "UserAccounts",
                sql: "[Role] IN (N'Admin', N'Censor', N'Author', N'Reader')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UserAccounts_Role",
                table: "UserAccounts");

            migrationBuilder.Sql(
                "UPDATE [UserAccounts] SET [Role] = N'User' WHERE [Role] = N'Reader';");
        }
    }
}
