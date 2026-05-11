using InfoTrack.Domain.Entities;

namespace InfoTrack.Domain.Interfaces;

/// <summary>
/// Contract for persisting and retrieving solicitor data.
/// Implemented in Infrastructure; depended on by Application.
/// </summary>
public interface ISolicitorRepository
{
    Task<SearchRun> CreateRunAsync(List<string> locations);
    Task<SearchRun?> GetRunAsync(int id);
    Task<List<SearchRun>> GetAllRunsAsync();
    Task AddSolicitorsAsync(List<Solicitor> solicitors);
    Task CompleteRunAsync(int runId, int total, string? error = null);
    Task<List<Solicitor>> GetSolicitorsByRunAsync(int runId);
    Task<List<Solicitor>> GetAllSolicitorsAsync();
}

/// <summary>
/// Contract for scraping a single location from solicitors.com.
/// Implemented in Infrastructure; depended on by Application.
/// </summary>
public interface ISolicitorScraperService
{
    Task<List<Solicitor>> ScrapeLocationAsync(string location, int searchRunId, CancellationToken ct = default);
}
