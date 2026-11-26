# ScreenScout — Post-Launch Operations, Monitoring & Prioritized Backlog

## 1. Live Production Topology (Railway)
- **Project:** `screenscout` (`development` environment)
- **Web (`web`):** https://screenscout.up.railway.app
- **API (`api`):** https://screenscout-api.up.railway.app
- **Database (`Postgres`):** Internal `${{Postgres.DATABASE_URL}}`
- **Service-to-Service SSR:** Next.js SSR fetches API data via `API_INTERNAL_BASE_URL` (`http://${{api.RAILWAY_PRIVATE_DOMAIN}}:8080`) with public `NEXT_PUBLIC_API_BASE_URL` for client-side filters and `/go/{showtimeId}` redirects.

## 2. Post-Launch Monitoring Plan (Dec 2026 Release Window)
### Automated Health & Ingestion Checks
- **Endpoint:** `GET https://screenscout-api.up.railway.app/api/v1/health` (`Cache-Control: no-store`)
  - Healthy when `database === "connected"` and `status === "ok"`.
  - Degraded when any connector reports `isStale: true` (`lastSuccessAt > 2h`), flipping `status` to `"degraded_ingestion"` while returning HTTP `200` so Railway does not crash-loop the web process during upstream cinema outages.
- **External Uptime Monitor:** Point a free monitor (e.g., UptimeRobot / Better Stack) at `/api/v1/health` every 5 minutes, alerting on HTTP `!= 200` OR JSON substring `"degraded_ingestion"`.
- **Railway Project Webhooks:** Subscribe to `Deployment.failed`, `Deployment.crashed`, and `Deployment.oom_killed` notifications in Railway dashboard.

### Admin Runbook (`/api/v1/admin/ingest`)
Requires `X-Admin-Key: <Admin__ApiKey>` header in Production:
- Inspect recent scrape attempts & upstream errors:
  `GET /api/v1/admin/ingest/runs?limit=25`
- Manually trigger a connector refresh:
  `POST /api/v1/admin/ingest/genesis`
  `POST /api/v1/admin/ingest/silverbird`
  `POST /api/v1/admin/ingest/blue_pictures`
  `POST /api/v1/admin/ingest/filmhouse-prices`

### Scraper Fragility Watchpoints
- **Genesis / Silverbird / Blue Pictures:** Direct HTML parsers rely on CSS selectors (`.jacro-showtime-list`, `p.cinema_page_showtime`, `.ova_movie_single`). Watch `ItemsFound == 0` trends in `ScrapeRuns`.
- **Blocked Upstreams:** `api.reachcinema.io` (`401`) and `ticketing.eu.veezi.com` (`403`) remain blocked without partner credentials and are intentionally not bypassed. Missing showtimes expire cleanly after `12h` via `FreshnessHelper`.
- **Peak Release-Day Load (Dec 18, 2026):** Before *Avengers: Doomsday* presale drops, double-check Railway memory metrics (`api` ~256–384 MB, `web` ~256 MB) and set `Email__ResendApiKey` if real outbound emails are needed alongside VAPID Web Push.

## 3. Prioritized Post-MVP Backlog (Dec 19+)
1. **P1 — Partner / Official Cinema Feeds (Filmhouse, Ozone, Viva, EbonyLife):** Apply for official read-only/partner schedule feeds (e.g., Syticks MERPI / Filmhouse partner endpoint) to fill price gaps cleanly without brittle HTML parsing.
2. **P1 — Outbound Email Delivery (\$0 Gmail SMTP or Resend):** Either set `Email__SmtpUsername` (`you@gmail.com`) + `Email__SmtpPassword` (16-char Google App Password) on the Railway `api` service for \$0 free delivery (up to 500 emails/day, no domain needed), or later set `Email__ResendApiKey` + verified custom domain in `Email__FromAddress`.
3. **P2 — Seat-Availability / Exact Ticket Tier Coverage:** Expand `PriceKind` breakdown across IMAX / 3D / VIP / Couple beds where cinema APIs expose tier inventory.
4. **P2 — Multi-City Expansion (`Abuja`, `Port Harcourt`, `Ibadan`):** Seed `cities`, `areas`, and `cinemas` rows (schema and `/api/v1/cities/{citySlug}` routing are already multi-city ready) + add city switcher in `SiteShell`.
5. **P3 — Historical Price & Trend Visualization + Affiliate Tracking:** Surface `/movies/{slug}/price-history` charts in the UI and export anonymized `OutboundClicks` cohort metrics by cinema chain.
