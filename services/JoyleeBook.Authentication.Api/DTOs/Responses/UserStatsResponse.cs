namespace JoyleeBook.Authentication.Api.DTOs.Responses;

public sealed record UserStatsResponse(int Total, int Active, int Banned, int Admins);
