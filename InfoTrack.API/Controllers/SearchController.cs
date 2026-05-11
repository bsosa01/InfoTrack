using InfoTrack.Shared.DTOs;
using InfoTrack.Application.Interfaces;
using InfoTrack.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace InfoTrack.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly ISearchRunService _searchRunService;
    private readonly ISolicitorRepository _repo;
    private readonly IConfiguration _config;

    public SearchController(
        ISearchRunService searchRunService,
        ISolicitorRepository repo,
        IConfiguration config)
    {
        _searchRunService = searchRunService;
        _repo = repo;
        _config = config;
    }

    /// <summary>Returns the default locations list from config.</summary>
    [HttpGet("locations/defaults")]
    public IActionResult GetDefaultLocations()
    {
        var locations = _config.GetSection("ScrapeSettings:DefaultLocations")
                               .Get<List<string>>() ?? new List<string>();
        return Ok(locations);
    }

    /// <summary>Kick off a scrape for the supplied locations.</summary>
    [HttpPost("run")]
    public async Task<IActionResult> StartSearch([FromBody] StartSearchRequest request)
    {
        if (request.Locations is null || request.Locations.Count == 0)
            return BadRequest("At least one location is required.");

        var runId = await _searchRunService.StartSearchAsync(request.Locations);
        return Ok(new { runId });
    }

    /// <summary>List all past search runs (summary only).</summary>
    [HttpGet("runs")]
    public async Task<IActionResult> GetRuns()
    {
        var runs = await _repo.GetAllRunsAsync();
        var dtos = runs.Select(r => new SearchRunDto(
            r.Id,
            r.RunAt,
            JsonSerializer.Deserialize<List<string>>(r.LocationsJson) ?? new(),
            r.TotalResults,
            r.IsComplete,
            r.ErrorMessage)).ToList();
        return Ok(dtos);
    }

    /// <summary>Full detail for one run including all solicitors.</summary>
    [HttpGet("runs/{id:int}")]
    public async Task<IActionResult> GetRun(int id)
    {
        var run = await _repo.GetRunAsync(id);
        if (run is null) return NotFound();

        var dto = new SearchRunDetailDto(
            run.Id,
            run.RunAt,
            JsonSerializer.Deserialize<List<string>>(run.LocationsJson) ?? new(),
            run.TotalResults,
            run.IsComplete,
            run.ErrorMessage,
            run.Solicitors.Select(s => new SolicitorDto(
                s.Id, s.Name, s.Location, s.Address, s.Phone,
                s.Email, s.Website, s.Rating, s.ReviewCount,
                s.Description, s.ProfileUrl, s.ScrapedAt)).ToList());

        return Ok(dto);
    }

    /// <summary>Insight report for a specific run.</summary>
    [HttpGet("runs/{id:int}/insights")]
    public async Task<IActionResult> GetInsights(int id)
    {
        var run = await _repo.GetRunAsync(id);
        if (run is null) return NotFound();
        var insights = await _searchRunService.GetInsightsAsync(id);
        return Ok(insights);
    }
}
