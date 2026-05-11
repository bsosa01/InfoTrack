namespace InfoTrack.Domain.Entities;

/// <summary>
/// Represents a solicitor scraped from solicitors.com
/// </summary>
public class Solicitor
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public double? Rating { get; set; }
    public int? ReviewCount { get; set; }
    public string? Description { get; set; }
    public string? ProfileUrl { get; set; }
    public int SearchRunId { get; set; }
    public SearchRun SearchRun { get; set; } = null!;
    public DateTime ScrapedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Represents one execution of the scraper across a set of locations
/// </summary>
public class SearchRun
{
    public int Id { get; set; }
    public DateTime RunAt { get; set; } = DateTime.UtcNow;

    /// <summary>Locations stored as a JSON array string for persistence.</summary>
    public string LocationsJson { get; set; } = "[]";

    public int TotalResults { get; set; }
    public bool IsComplete { get; set; }
    public string? ErrorMessage { get; set; }
    public ICollection<Solicitor> Solicitors { get; set; } = new List<Solicitor>();
}
