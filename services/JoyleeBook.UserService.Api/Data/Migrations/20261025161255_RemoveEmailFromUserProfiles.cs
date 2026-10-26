using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.UserService.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveEmailFromUserProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Email",
                table: "UserProfiles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "UserProfiles",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);
        }
    }
}
