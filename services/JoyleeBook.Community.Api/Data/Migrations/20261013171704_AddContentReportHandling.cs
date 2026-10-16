using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Community.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContentReportHandling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "HandledAt",
                table: "ContentReports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HandledByUserId",
                table: "ContentReports",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ModeratorNote",
                table: "ContentReports",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HandledAt",
                table: "ContentReports");

            migrationBuilder.DropColumn(
                name: "HandledByUserId",
                table: "ContentReports");

            migrationBuilder.DropColumn(
                name: "ModeratorNote",
                table: "ContentReports");
        }
    }
}
