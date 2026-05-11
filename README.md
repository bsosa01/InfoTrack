# InfoTrack – Solicitor Finder

A .NET 9 Clean Architecture solution that scrapes solicitor contact details from [solicitors.com](https://www.solicitors.com/conveyancing.html), persists results to PostgreSQL, and presents an insight report in a Blazor WebAssembly SPA styled with MudBlazor.

---

## Prerequisites

| Tool | Version |
|------|---------|
| .NET SDK | 9.0+ |
| PostgreSQL | 14+ |

---

## Database Setup

1. Create a database named `infotrack` in PostgreSQL (via pgAdmin or psql)
2. Update the connection string in `InfoTrack.API/appsettings.json`:

```json
"DefaultConnection": "Host=localhost;Port=5432;Database=infotrack;Username=YOUR_USER;Password=YOUR_PASSWORD"
```

Tables are created automatically on first run — no migration steps required.

---

## Running the Application

### Terminal 1 — API (http://localhost:5000)
```bash
cd InfoTrack.API
dotnet run
```

Swagger UI available at: `http://localhost:5000/swagger`

### Terminal 2 — Blazor SPA (http://localhost:5001)
```bash
cd InfoTrack.Blazor
dotnet run
```

Open `http://localhost:5001` in your browser.

