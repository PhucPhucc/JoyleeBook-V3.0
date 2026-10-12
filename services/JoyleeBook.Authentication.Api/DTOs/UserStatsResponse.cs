namespace JoyleeBook.Authentication.Api.DTOs;

public sealed record UserStatsResponse(int Total, int Active, int Banned, int Admins);
