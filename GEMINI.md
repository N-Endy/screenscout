# Project Workspace Rules & Stack Decisions

## Product Context
- **Goal:** A mobile-first web app that helps people find the cheapest available movie tickets (and where to book them) for a specific movie or any movie in their area.
- **Target Market:** Lagos, Nigeria to start; design the data model and routing so additional cities can be added cleanly.
- **Currency & Locale:** Prices in local currency (`NGN` / `₦` for Lagos); timezone-aware showtimes (`Africa/Lagos` for Lagos).
- **Business Boundary:** The app does **not** sell tickets. It aggregates showtimes, prices, availability, and locations, and links out to each cinema's official booking page.

## Decided Tech Stack (Do Not Re-litigate Unless Blocked)
- **Monorepo Layout:** `/api`, `/web`, `/docs`
- **Backend (`/api`):**
  - ASP.NET Core Web API (.NET 10)
  - Entity Framework Core (EF Core)
  - PostgreSQL
  - Hangfire for scheduled scraping/ingestion jobs
- **Frontend (`/web`):**
  - Next.js (App Router) + TypeScript
  - Tailwind CSS + shadcn/ui
  - TanStack Query
  - Leaflet / MapLibre with OpenStreetMap
  - PWA with Web Push for alerts
  - Server-rendered (SSR) movie and cinema pages for SEO
- **Infrastructure Philosophy:** Solo developer — favor simple, maintainable, low-cost infrastructure.

## Working Rules
- **Phased Execution:** Finish each phase, provide a summary under 200 words, and wait for explicit user approval before starting the next phase. Do not jump ahead.
- **Major Decisions:** Ask the user before making major decisions (stack changes, paid services, legal gray areas).
- **Real Data Over Mocks:** Prefer real data and working vertical slices over mocked placeholders. If mocking is temporarily necessary, label it clearly and state what replaces it.
- **Data Honesty:** Never present guessed or stale prices or availability as fact. Always surface provenance/source and `last_updated` freshness timestamps.
- **Living Repo Docs:** Maintain a running `DECISIONS.md` and `TODO.md` in the repository.

## Environment & Verification Rules
- **Plan First:** Produce a plan artifact and wait for user approval before large changes.
- **Browser Verification:** After each frontend milestone, run the app and verify the UI in the browser at mobile (`375px`) and desktop widths. Report any console errors and attach screenshots.
- **Quality Gate:** Run tests and the build before declaring any milestone done.
- **Git Discipline:** Commit in small steps with clear commit messages.
