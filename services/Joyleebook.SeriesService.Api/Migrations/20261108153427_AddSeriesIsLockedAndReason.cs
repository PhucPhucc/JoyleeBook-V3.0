using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.SeriesService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSeriesIsLockedAndReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLocked",
                table: "Series",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LockedReason",
                table: "Series",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsLocked",
                table: "Series");

            migrationBuilder.DropColumn(
                name: "LockedReason",
                table: "Series");
        }
    }
}
