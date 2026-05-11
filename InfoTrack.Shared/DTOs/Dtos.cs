namespace InfoTrack.Shared.DTOs;

public record SolicitorDto(
    int Id,
    string Name,
    string Location,
    string? Address,
    string? Phone,
    string? Email,
    string? Website,
    double? Rating,
    int? ReviewCount,
    string? Description,
    string? ProfileUrl,
    DateTime ScrapedAt
);

public record SearchRunDto(
    int Id,
    DateTime RunAt,
    List<string> Locations,
    int TotalResults,
    bool IsComplete,
    string? ErrorMessage
);

public record SearchRunDetailDto(
    int Id,
    DateTime RunAt,
    List<string> Locations,
    int TotalResults,
    bool IsComplete,
    string? ErrorMessage,
    List<SolicitorDto> Solicitors
);

public record StartSearchRequest(List<string> Locations);

public record InsightDto(
    List<LocationInsight> ByLocation,
    List<SolicitorDto> TopRated,
    List<NewSolicitorAlert> NewSolicitors
);

public record LocationInsight(
    string Location,
    int Count,
    double? AverageRating,
    int TotalReviews
);

public record NewSolicitorAlert(
    string Name,
    string Location,
    DateTime FirstSeen
);
