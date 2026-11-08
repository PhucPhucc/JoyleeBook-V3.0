using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Community.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCommentReportHandling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "Comments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "HandledAt",
                table: "CommentReports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HandledByUserId",
                table: "CommentReports",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ModeratorNote",
                table: "CommentReports",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsHidden",
                table: "Comments");

            migrationBuilder.DropColumn(
                name: "HandledAt",
                table: "CommentReports");

            migrationBuilder.DropColumn(
                name: "HandledByUserId",
                table: "CommentReports");

            migrationBuilder.DropColumn(
                name: "ModeratorNote",
                table: "CommentReports");
        }
    }
}
