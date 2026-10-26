namespace JoyleeBook.Authentication.Api.DTOs;

public sealed record SystemUserStatisticsResponse(
    int TotalUsers,
    int ActiveUsers,
    int BannedUsers,
    int Admins,
    int Censors,
    int Authors,
    int Readers,
    int NewUsersInPeriod
);
