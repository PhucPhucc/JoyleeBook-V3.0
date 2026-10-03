using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Community.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameRatingStoryIdToSeriesId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StoryId",
                table: "Ratings",
                newName: "SeriesId");

            migrationBuilder.RenameIndex(
                name: "IX_Ratings_StoryId_UserId",
                table: "Ratings",
                newName: "IX_Ratings_SeriesId_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Ratings_StoryId",
                table: "Ratings",
                newName: "IX_Ratings_SeriesId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SeriesId",
                table: "Ratings",
                newName: "StoryId");

            migrationBuilder.RenameIndex(
                name: "IX_Ratings_SeriesId_UserId",
                table: "Ratings",
                newName: "IX_Ratings_StoryId_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Ratings_SeriesId",
                table: "Ratings",
                newName: "IX_Ratings_StoryId");
        }
    }
}
