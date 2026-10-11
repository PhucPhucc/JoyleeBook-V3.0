namespace JoyleeBook.Web.Models.AuthorApplication;

public sealed record SubmitAuthorApplicationRequest(string? Message);

public sealed record ReviewAuthorApplicationRequest(string? Note);

public sealed record PendingCountResponse(int Count);
