using InfoTrack.Shared.DTOs;
using System.Net.Http.Json;

namespace InfoTrack.Blazor.Services;

public interface ISolicitorApiService
{
    Task<List<string>> GetDefaultLocationsAsync();
    Task<int> StartSearchAsync(List<string> locations);
    Task<List<SearchRunDto>> GetRunsAsync();
    Task<SearchRunDetailDto?> GetRunDetailAsync(int id);
    Task<InsightDto?> GetInsightsAsync(int id);
}

public class SolicitorApiService : ISolicitorApiService
{
    private readonly HttpClient _http;

    public SolicitorApiService(HttpClient http) => _http = http;

    public async Task<List<string>> GetDefaultLocationsAsync() =>
        await _http.GetFromJsonAsync<List<string>>("api/search/locations/defaults") ?? new();

    public async Task<int> StartSearchAsync(List<string> locations)
    {
        var resp = await _http.PostAsJsonAsync("api/search/run", new { Locations = locations });
        resp.EnsureSuccessStatusCode();
        var result = await resp.Content.ReadFromJsonAsync<RunResponse>();
        return result?.RunId ?? 0;
    }

    public async Task<List<SearchRunDto>> GetRunsAsync() =>
        await _http.GetFromJsonAsync<List<SearchRunDto>>("api/search/runs") ?? new();

    public async Task<SearchRunDetailDto?> GetRunDetailAsync(int id) =>
        await _http.GetFromJsonAsync<SearchRunDetailDto>($"api/search/runs/{id}");

    public async Task<InsightDto?> GetInsightsAsync(int id) =>
        await _http.GetFromJsonAsync<InsightDto>($"api/search/runs/{id}/insights");

    private record RunResponse(int RunId);
}
