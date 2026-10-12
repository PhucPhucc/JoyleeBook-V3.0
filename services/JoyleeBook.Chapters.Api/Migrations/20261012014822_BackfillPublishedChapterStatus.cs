using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JoyleeBook.Chapters.Api.Migrations
{
    /// <inheritdoc />
    public partial class BackfillPublishedChapterStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // AddChapterStatus thêm cột Status mặc định 0 (Draft). Chương đã xuất bản theo mô hình cũ
            // (PublishedAt có giá trị) phải chuyển sang Published (2) để độc giả vẫn thấy.
            migrationBuilder.Sql(
                "UPDATE [Chapters] SET [Status] = 2 WHERE [PublishedAt] IS NOT NULL AND [Status] = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không khôi phục: không phân biệt được chương nào đã được backfill với chương được duyệt sau đó.
        }
    }
}
