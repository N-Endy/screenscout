# ScreenScout — Lagos Movie Ticket Finder

Mobile-first web app aggregating cinema showtimes, ticket prices, availability, and locations across Lagos, Nigeria (and extensible to additional cities). It does **not** sell tickets — it links out to each cinema's official booking page.

## Monorepo Layout
- `/api` — ASP.NET Core (.NET 10) Web API, EF Core + PostgreSQL, Hangfire ingestion worker
- `/web` — Next.js (App Router, TypeScript), Tailwind CSS, shadcn/ui, TanStack Query, Leaflet/OSM
- `/docs` — Architecture notes, setup guides, and operational docs

## Local Development Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Node.js 22+](https://nodejs.org/) & `npm`
- PostgreSQL 16+ (local instance or Railway dev database)

## Running Locally

### 1. Database
Set your PostgreSQL connection string (Npgsql format or `postgresql://...` URI) in a gitignored `api/src/DoomsDay.Api/appsettings.Local.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "postgresql://postgres:<password>@<host>:<port>/railway"
  }
}
```
Or pass `ConnectionStrings__DefaultConnection` / `DATABASE_PUBLIC_URL` as an environment variable.

Apply EF Core migrations manually if needed (the API also auto-migrates and seeds Lagos data on startup when `Database__AutoMigrateAndSeed=true`):
```bash
cd api
dotnet tool restore
dotnet ef database update --project src/DoomsDay.Api
```

### 2. Backend API (`/api`)
```bash
cd api
dotnet run --project src/DoomsDay.Api
```
Health check: `GET http://localhost:5110/api/v1/health` (or the port printed by Kestrel).

### 3. Frontend Web (`/web`)
```bash
cd web
cp .env.example .env.local
npm install
npm run dev
```
Open `http://localhost:3000`.

## Running Tests & Checks
```bash
# Backend
cd api && dotnet test

# Frontend
cd web && npm run lint && npm run typecheck && npm test && npm run build
```
