using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Authentication.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueUserAccountEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Dữ liệu cũ có thể trùng email (vd tài khoản demo và tài khoản Google cùng email).
            // Giữ email cho tài khoản liên kết Google rồi tới tài khoản tạo sớm nhất; các bản còn lại bỏ email để tạo được unique index.
            migrationBuilder.Sql("""
                WITH Ranked AS (
                    SELECT Email, ROW_NUMBER() OVER (
                        PARTITION BY Email
                        ORDER BY CASE WHEN GoogleSubject IS NULL THEN 1 ELSE 0 END, CreatedAtUtc, Id) AS RowNumber
                    FROM UserAccounts
                    WHERE Email IS NOT NULL
                )
                UPDATE Ranked SET Email = NULL WHERE RowNumber > 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccounts_Email",
                table: "UserAccounts",
                column: "Email",
                unique: true,
                filter: "[Email] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserAccounts_Email",
                table: "UserAccounts");
        }
    }
}
