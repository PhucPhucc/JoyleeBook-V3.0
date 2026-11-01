using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Analytics.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialInteractionEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InteractionEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Target = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SeriesId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ChapterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InteractionEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InteractionEvents_OccurredAtUtc_Type",
                table: "InteractionEvents",
                columns: new[] { "OccurredAtUtc", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_InteractionEvents_Type_SeriesId_OccurredAtUtc",
                table: "InteractionEvents",
                columns: new[] { "Type", "SeriesId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InteractionEvents");
        }
    }
}
