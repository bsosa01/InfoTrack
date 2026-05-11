using InfoTrack.Domain.Entities;
using InfoTrack.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using System.Web;

namespace InfoTrack.Infrastructure.Scraping;

/// <summary>
/// Hand-rolled HTML scraper — zero third-party parsing dependencies.
/// Uses Regex and string operations to extract solicitor listings from solicitors.com.
/// </summary>
public class SolicitorScraperService : ISolicitorScraperService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<SolicitorScraperService> _logger;

    public SolicitorScraperService(
        HttpClient http,
        IConfiguration config,
        ILogger<SolicitorScraperService> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public async Task<List<Solicitor>> ScrapeLocationAsync(
        string location, int searchRunId, CancellationToken ct = default)
    {
        try
        {
            var baseUrl = _config["ScrapeSettings:BaseUrl"]
                          ?? "https://www.solicitors.com/conveyancing";

            var url = $"{baseUrl}+{location.ToLower().Replace(" ", "+")}.html";
            _logger.LogInformation("Scraping {Url}", url);

            var html = await _http.GetStringAsync(url, ct);
            var results = ParseListings(html, location, searchRunId);

            _logger.LogInformation("Parsed {Count} solicitors for {Location}", results.Count, location);
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Scrape failed for {Location}", location);
            return new List<Solicitor>();
        }
    }

    // ── Parsing ───────────────────────────────────────────────────────────────

    private static List<Solicitor> ParseListings(string html, string location, int searchRunId)
    {
        var solicitors = new List<Solicitor>();
        var blocks = ExtractBlocks(html);

        foreach (var block in blocks)
        {
            var s = ParseBlock(block, location, searchRunId);
            if (s is not null)
                solicitors.Add(s);
        }

        return solicitors;
    }

    /// <summary>
    /// Splits the page HTML into individual solicitor blocks.
    /// solicitors.com wraps each result in: &lt;div class="result-item"&gt;
    /// </summary>
    private static List<string> ExtractBlocks(string html)
    {
        var matches = Regex.Matches(html,
            @"<div[^>]*class=""result-item[^""]*""[^>]*>(.*?)</div>\s*(?=<div[^>]*class=""result-item|$)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        return matches.Select(m => m.Value).ToList();
    }

    private static Solicitor? ParseBlock(string block, string location, int searchRunId)
    {
        var name = ExtractName(block);
        if (string.IsNullOrWhiteSpace(name)) return null;

        return new Solicitor
        {
            Name        = name,
            Location    = location,
            Address     = ExtractAddress(block),
            Phone       = ExtractPhone(block),
            Email       = ExtractEmail(block),
            Website     = ExtractWebsite(block),
            Rating      = ExtractRating(block),
            ReviewCount = ExtractReviewCount(block),
            Description = ExtractDescription(block),
            ProfileUrl  = ExtractProfileUrl(block),
            SearchRunId = searchRunId,
            ScrapedAt   = DateTime.UtcNow
        };
    }

    // ── Field extractors ──────────────────────────────────────────────────────

    private static string? ExtractName(string block)
    {
        var m = Regex.Match(block, @"<span[^>]*class=""h2""[^>]*>(.*?)</span>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (!m.Success) return null;

        var raw = Regex.Replace(m.Groups[1].Value, @"<div[^>]*>.*?</div>", "", RegexOptions.Singleline);
        raw = Regex.Replace(raw, @"<span[^>]*>.*?</span>", "", RegexOptions.Singleline);
        raw = Regex.Replace(raw, @"<[^>]+>", "");
        return HttpUtility.HtmlDecode(raw.Trim());
    }

    private static string? ExtractAddress(string block)
    {
        var m = Regex.Match(block, @"<address>(.*?)</address>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (!m.Success) return null;
        return HttpUtility.HtmlDecode(StripTags(m.Groups[1].Value).Trim());
    }

    private static string? ExtractPhone(string block)
    {
        var m = Regex.Match(block, @"href=""tel:([^""]+)""", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static string? ExtractEmail(string block)
    {
        // The site uses an enquiry form rather than exposing real email addresses.
        // We store the contact form URL so the CEO still has a clickable contact link.
        var m = Regex.Match(block, @"href=""(/enquiry-form\.asp[^""]+)""", RegexOptions.IgnoreCase);
        return m.Success ? "https://www.solicitors.com" + HttpUtility.HtmlDecode(m.Groups[1].Value) : null;
    }

    private static string? ExtractWebsite(string block)
    {
        var m = Regex.Match(block,
            @"<a[^>]*href=""(https?://[^""]+)""[^>]*rel=""nofollow""",
            RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value.Trim() : null;
    }

    private static double? ExtractRating(string block)
    {
        var revBlock = Regex.Match(block,
            @"<span[^>]*class=""rev-results""[^>]*>(.*?)</span>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (!revBlock.Success) return null;

        var fullStars = Regex.Matches(revBlock.Groups[1].Value, @"star-full").Count;
        var halfStars = Regex.Matches(revBlock.Groups[1].Value, @"star-half").Count;
        var rating = fullStars + (halfStars * 0.5);
        return rating > 0 ? rating : null;
    }

    private static int? ExtractReviewCount(string block)
    {
        var m = Regex.Match(block, @"\((\d+)\)</span>", RegexOptions.IgnoreCase);
        return m.Success && int.TryParse(m.Groups[1].Value, out var n) ? n : null;
    }

    private static string? ExtractDescription(string block)
    {
        var m = Regex.Match(block, @"<p>(.*?)</p>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (!m.Success) return null;
        var text = StripTags(m.Groups[1].Value).Trim();
        return string.IsNullOrWhiteSpace(text) ? null : HttpUtility.HtmlDecode(text);
    }

    private static string? ExtractProfileUrl(string block)
    {
        var m = Regex.Match(block,
            @"href=""(/[^""]+\.html)""[^>]*class=""link-map""",
            RegexOptions.IgnoreCase);
        return m.Success ? "https://www.solicitors.com" + m.Groups[1].Value : null;
    }

    private static string StripTags(string html) =>
        Regex.Replace(html, @"<[^>]+>", string.Empty);
}
