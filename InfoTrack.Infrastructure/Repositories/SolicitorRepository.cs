using InfoTrack.Domain.Entities;
using InfoTrack.Domain.Interfaces;
using InfoTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace InfoTrack.Infrastructure.Repositories;

/// <summary>
/// EF Core / PostgreSQL implementation of ISolicitorRepository.
/// The Application layer never sees EF Core — it only calls this via the interface.
/// </summary>
public class SolicitorRepository : ISolicitorRepository
{
    private readonly AppDbContext _db;

    public SolicitorRepository(AppDbContext db) => _db = db;

    public async Task<SearchRun> CreateRunAsync(List<string> locations)
    {
        var run = new SearchRun
        {
            RunAt = DateTime.UtcNow,
            LocationsJson = JsonSerializer.Serialize(locations),
            IsComplete = false
        };
        _db.SearchRuns.Add(run);
        await _db.SaveChangesAsync();
        return run;
    }

    public async Task<SearchRun?> GetRunAsync(int id) =>
        await _db.SearchRuns.Include(r => r.Solicitors).FirstOrDefaultAsync(r => r.Id == id);

    public async Task<List<SearchRun>> GetAllRunsAsync() =>
        await _db.SearchRuns.OrderByDescending(r => r.RunAt).ToListAsync();

    public async Task AddSolicitorsAsync(List<Solicitor> solicitors)
    {
        _db.Solicitors.AddRange(solicitors);
        await _db.SaveChangesAsync();
    }

    public async Task CompleteRunAsync(int runId, int total, string? error = null)
    {
        var run = await _db.SearchRuns.FindAsync(runId);
        if (run is null) return;
        run.IsComplete = true;
        run.TotalResults = total;
        run.ErrorMessage = error;
        await _db.SaveChangesAsync();
    }

    public async Task<List<Solicitor>> GetSolicitorsByRunAsync(int runId) =>
        await _db.Solicitors.Where(s => s.SearchRunId == runId).ToListAsync();

    public async Task<List<Solicitor>> GetAllSolicitorsAsync() =>
        await _db.Solicitors.Include(s => s.SearchRun).ToListAsync();
}
