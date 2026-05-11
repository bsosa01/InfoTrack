using InfoTrack.Shared.DTOs;
using InfoTrack.Application.Interfaces;
using InfoTrack.Domain.Entities;
using InfoTrack.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace InfoTrack.Application.Services;

/// <summary>
/// Orchestrates a scrape across multiple locations, persists results,
/// and produces insight reports. Depends only on Domain interfaces —
/// no knowledge of EF Core, HTTP, or PostgreSQL.
/// </summary>
public class SearchRunService : ISearchRunService
{
    private readonly ISolicitorScraperService _scraper;
    private readonly ISolicitorRepository _repo;
    private readonly ILogger<SearchRunService> _logger;

    public SearchRunService(
        ISolicitorScraperService scraper,
        ISolicitorRepository repo,
        ILogger<SearchRunService> logger)
    {
        _scraper = scraper;
        _repo = repo;
        _logger = logger;
    }

    public async Task<int> StartSearchAsync(List<string> locations)
    {
        var run = await _repo.CreateRunAsync(locations);
        var allSolicitors = new List<Solicitor>();

        foreach (var location in locations)
        {
            var found = await _scraper.ScrapeLocationAsync(location, run.Id);
            allSolicitors.AddRange(found);
        }

        await _repo.AddSolicitorsAsync(allSolicitors);
        await _repo.CompleteRunAsync(run.Id, allSolicitors.Count);

        _logger.LogInformation("Search run {Id} complete — {Total} total solicitors", run.Id, allSolicitors.Count);
        return run.Id;
    }

    public async Task<InsightDto> GetInsightsAsync(int runId)
    {
        var solicitors = await _repo.GetSolicitorsByRunAsync(runId);
        var allSolicitors = await _repo.GetAllSolicitorsAsync();

        var byLocation = solicitors
            .GroupBy(s => s.Location)
            .Select(g =>
            {
                var rated = g.Where(s => s.Rating.HasValue).Select(s => s.Rating!.Value).ToList();
                return new LocationInsight(
                    g.Key,
                    g.Count(),
                    rated.Any() ? Math.Round(rated.Average(), 2) : null,
                    g.Sum(s => s.ReviewCount ?? 0));
            })
            .OrderByDescending(l => l.Count)
            .ToList();

        var topRated = solicitors
            .Where(s => s.Rating.HasValue)
            .OrderByDescending(s => s.Rating)
            .ThenByDescending(s => s.ReviewCount)
            .Take(10)
            .Select(ToDto)
            .ToList();

        // New solicitor detection: names not seen in any earlier run
        var earlierNames = allSolicitors
            .Where(s => s.SearchRunId != runId)
            .Select(s => s.Name.ToLowerInvariant())
            .ToHashSet();

        var newSolicitors = solicitors
            .Where(s => !earlierNames.Contains(s.Name.ToLowerInvariant()))
            .Select(s => new NewSolicitorAlert(s.Name, s.Location, s.ScrapedAt))
            .ToList();

        return new InsightDto(byLocation, topRated, newSolicitors);
    }

    private static SolicitorDto ToDto(Solicitor s) => new(
        s.Id, s.Name, s.Location, s.Address, s.Phone,
        s.Email, s.Website, s.Rating, s.ReviewCount,
        s.Description, s.ProfileUrl, s.ScrapedAt);
}
