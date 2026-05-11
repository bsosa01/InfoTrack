using InfoTrack.Application.Interfaces;
using InfoTrack.Application.Services;
using InfoTrack.Domain.Interfaces;
using InfoTrack.Infrastructure.Data;
using InfoTrack.Infrastructure.Repositories;
using InfoTrack.Infrastructure.Scraping;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── Controllers & Swagger ─────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
    c.SwaggerDoc("v1", new() { Title = "InfoTrack Solicitor Scraper", Version = "v1" }));

// ── Database ──────────────────────────────────────────────────────────────────
var useInMemory = builder.Configuration.GetValue<bool>("UseInMemoryDatabase");
if (useInMemory)
    builder.Services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase("InfoTrackDb"));
else
    builder.Services.AddDbContext<AppDbContext>(o =>
        o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── HTTP Client for scraping ──────────────────────────────────────────────────
builder.Services.AddHttpClient<ISolicitorScraperService, SolicitorScraperService>(client =>
{
    client.DefaultRequestHeaders.Add("User-Agent",
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
        "(KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36");
    client.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// ── Application & Infrastructure services ────────────────────────────────────
builder.Services.AddScoped<ISolicitorRepository, SolicitorRepository>();
builder.Services.AddScoped<ISearchRunService, SearchRunService>();

// ── CORS for Blazor WASM ──────────────────────────────────────────────────────
builder.Services.AddCors(o => o.AddPolicy("BlazorPolicy", p =>
    p.WithOrigins(
        "http://localhost:5001", "https://localhost:5001",
        "http://localhost:5173", "http://localhost:7001")
     .AllowAnyHeader()
     .AllowAnyMethod()));

var app = builder.Build();

// ── Ensure DB exists on startup ───────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (!useInMemory)
        db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("BlazorPolicy");
app.UseAuthorization();
app.MapControllers();
app.Run();
