using System.ComponentModel.DataAnnotations;

namespace JoyleeBook.Web.Shared.Models.Chapter;

public sealed record RejectChapterRequest(
    [Required, StringLength(1000, MinimumLength = 1)]
    string Reason
);
