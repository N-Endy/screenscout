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
- [x] **M7:** Railway deployment (`Postgres`, `api`, `web`), live smoke tests, launch checklist
  - *Live URLs:* Web `https://screenscout.up.railway.app` · API `https://screenscout-api.up.railway.app`
  - *Verified:* Dual-stack container startup, internal `Postgres` & `api.railway.internal` wiring, VAPID Web Push keys enabled, Hangfire live runs (`silverbird`, `blue_pictures`, `genesis` `isStale: false`), `/go/{id}` 302 redirect, `robots.txt` + dynamic `sitemap.xml`, and end-to-end browser checks (`375px` & `1280px`, 0 console/CORS errors).
  - *Launch Checklist (Optional Before Dec 18 Traffic):* Attach custom domain (update `NEXT_PUBLIC_SITE_URL`, `Cors__AllowedOrigins__0`, `App__FrontendBaseUrl`), set `Email__SmtpUsername` + `Email__SmtpPassword` on Railway `api` for \$0 Gmail SMTP email alerts (or `Email__ResendApiKey` later with a custom domain).

## Phase 4: Review & Launch
- [x] Security, scraping fragility & bug self-review (added SSRF push-endpoint domain/length guard in `BookingRedirectGuard.IsAllowedPushEndpoint` + `AlertsController`, reduced EF Core SQL log noise in `appsettings.json`, 44 API tests + 7 web tests passing)
- [x] Post-launch monitoring plan & prioritized backlog (documented in `docs/operations-and-backlog.md`)

## Post-Launch Gap Remediation
- [x] **Step 1:** Fix `HealthController` per-connector `lastSuccessAt` query + add `isBlocked`, WAT-aware Hangfire cadence, `Retry-After` handling, and inter-branch jitter
- [x] **Step 2:** `MailKit` multi-port SMTP (`587 -> 465` fallback) + `POST /api/v1/admin/ingest/test-email` container verification endpoint
- [x] **Step 3:** Audit Filmhouse (`403`), EbonyLife (`401 Bearer`), Sky (`-> reachcinema.io 401`) public feeds and document findings in `DECISIONS.md`
- [x] **Step 4:** Export PNG PWA icons (`192x192`, `512x512`, `apple-touch-icon.png`), wire into `manifest.ts` + `layout.tsx`, and add iOS Home Screen Web Push guidance
- [x] **Step 5:** Connect GitHub `origin` remote (`https://github.com/N-Endy/screenscout.git`), push `main`, verify CI (`Backend (.NET 10)` & `Frontend (Next.js)` green), and link Railway `api` + `web` auto-deploy with `checkSuites` enabled

## Pre-Dec 18 Readiness (No. 1)
- [x] GitHub Actions scheduled uptime & ingestion monitor (`.github/workflows/healthcheck.yml` every 10m + optional `DISCORD_WEBHOOK_URL` failure alert)
- [x] Partner outreach email templates & tracker (`docs/partner-outreach.md` for Syticks MERPI, Filmhouse, Reach Cinema, EbonyLife, Viva, Genesis)
- [x] Railway `Deployment.failed` / `Deployment.crashed` / `Deployment.oom_killed` webhook (configured on `screenscout` project via private `ntfy.sh` push topic; verified HTTP 200 via `test-webhook`)

## Post-MVP Features
- [x] **Seat-tier / format pricing breakdown (`2D`, `VIP`, `VVIP`, live-feed tiers):**
  - Added `CinemaPriceTier` entity + `AddCinemaPriceTiers` EF Core migration populated strictly from live-feed connectors (`SyncConnectorPriceTiersAsync`), removed unverified static Filmhouse `/ticket-prices` rates (`₦10,000` listed vs `₦12,000+` live checkout) & `ingest-filmhouse-prices` recurring job so cinemas without live feeds stay `Price on cinema site` / `View schedule`, and deduplicated `"VIP · VIP"` seat tiers via `ExperienceHelper`.
  - Exposed `formats` on `/api/v1/cities/{citySlug}/meta`, `?format=` filtering on `/movies`, `/movies/{slug}`, `/showtimes/search`, `/cinemas`, plus `tierBreakdown` & `priceTiers`.
  - Added `FormatFilterPills`, live-feed `PublishedPriceTiersGrid`, interactive `Format & Seat-Tier Breakdown` cards, SSR `no-store` fetch alignment, and `keepPreviousData` smooth transitions.
- [x] **Railway cost optimization:** Enabled workstation GC (`ServerGarbageCollection=false` + `DOTNET_GCConserveMemory=9`), reduced Hangfire `WorkerCount` to `1` with `1m` polling (`QueuePollInterval`/`SchedulePollingInterval`), enabled HTTPS Brotli/Gzip response compression on `api`, and added weekly 30-day DB retention pruning (`maintenance-prune-30d`).
- [x] **Multi-city rollout (`Lagos`, `Abuja`, `Port Harcourt`, `Ibadan`):** Added `GET /api/v1/cities`, `NigeriaSeedData` (seeding 8 additional cinemas across Abuja, Port Harcourt, and Ibadan, including live-scrapable Silverbird SEC/Jabi & Genesis Ceddi/PH branches), header `CitySwitcher` (`?city=` URL state), multi-city `sitemap.xml`, and dynamic city copy across all pages.
- [x] **Price-history UI & outbound analytics:** Enhanced `GET /api/v1/movies/{slug}/price-history?city=` with summary min/max stats, added `MoviePriceHistory` trend sparkline & snapshot log on `/movies/[slug]`, and added `GET /api/v1/analytics/outbound` (+ CSV export & `/analytics` dashboard) for anonymized click cohorts by chain, city, and format.
