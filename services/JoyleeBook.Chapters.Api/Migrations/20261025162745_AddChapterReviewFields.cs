using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Chapters.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddChapterReviewFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "Chapters",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "Chapters",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedBy",
                table: "Chapters",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "Chapters");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "Chapters");

            migrationBuilder.DropColumn(
                name: "ReviewedBy",
                table: "Chapters");
        }
    }
}
