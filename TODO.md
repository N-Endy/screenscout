# Project TODO & Milestone Roadmap

## Phase 1: Brainstorm & Validate
- [x] Validate problem, Lagos cinema ecosystem, MVP scope, monetization, and open questions
- [x] Save workspace rules to `GEMINI.md`

## Phase 2: Plan
- [x] Produce Phase 2 technical & product plan artifact (`plan.md`)
- [x] Initialize `DECISIONS.md` and `TODO.md`
- [x] User approval of Phase 2 Plan

## Phase 3: Build (Target Live Launch: Dec 15, 2026)
- [x] **M1:** Monorepo scaffolding (`/api`, `/web`, `/docs`), .NET 10 Web API + EF Core + PostgreSQL + Hangfire setup, `InitialCreate` migration, Lagos seed data (`areas`, `cinemas`), Next.js + Tailwind + TanStack Query + Vitest, GitHub Actions CI
  - *Verified:* EF Core `InitialCreate` migration, Hangfire PostgreSQL tables, and 15 Lagos cinemas seeded & live-tested against Railway dev Postgres (`doomsday` / `development`).
- [x] **M2:** `ICinemaConnector` pipeline + Connector #1 (`genesis`) E2E -> `silverbird`, `blue_pictures`, and `filmhouse-prices` + Hangfire recurring jobs + real HTML fixture tests (150 live Lagos showtimes verified in Railway Postgres)
- [x] **M3:** Search/query API (`/movies`, `/movies/{slug}`, `/showtimes/search`, `/cinemas`, `/cinemas/{slug}`, `/go/{id}`, `/report`) + Haversine distance + freshness rules + rate limiting + 33 passing API tests & live Railway verification
- [x] **M4:** Mobile-first frontend (search, "Showtimes Near Me", corridor/budget/format filters, List + OpenStreetMap Leaflet views, SSR movie & cinema detail pages, issue reporting, WhatsApp share) + browser verification (`375px` & `1280px`, 0 console errors)
- [x] **M5:** "Notify Me" alerts (PWA manifest + Service Worker VAPID Web Push, Resend/DevLog Email fallback, `AlertEvaluator` + Hangfire dispatch, `/alerts` + `/alerts/unsubscribe`, `/movies/{slug}/price-history`, featured `Avengers: Doomsday` seed) + 37 API tests, 6 frontend tests, & browser verification (`375px` & `1280px`)
- [x] **M6:** Hardening (`ProblemDetails`, JSON production logging, security & cache headers, per-connector health/staleness monitoring, SEO `robots.txt` + `sitemap.xml`, `error.tsx`/`not-found.tsx`, skip link accessibility, `/data-sources`, `/privacy`, `/terms`) + 39 API tests, 7 web tests, & browser verification (`375px` & `1280px`)
- [ ] **M7:** Railway deployment (`postgres`, `api`, `web`), live smoke tests, launch checklist

## Phase 4: Review & Launch
- [ ] Security, scraping fragility & bug self-review
- [ ] Post-launch monitoring plan & prioritized backlog (seat counts, Abuja/PH, affiliate tracking)
