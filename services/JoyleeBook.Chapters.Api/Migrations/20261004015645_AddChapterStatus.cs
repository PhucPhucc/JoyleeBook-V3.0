using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Chapters.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddChapterStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Chapters",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "Chapters");
        }
    }
}
