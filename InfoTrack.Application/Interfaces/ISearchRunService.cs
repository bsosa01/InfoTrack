using InfoTrack.Shared.DTOs;

namespace InfoTrack.Application.Interfaces;

/// <summary>
/// Orchestrates a full scrape run and generates insight reports.
/// </summary>
public interface ISearchRunService
{
    Task<int> StartSearchAsync(List<string> locations);
    Task<InsightDto> GetInsightsAsync(int runId);
}
