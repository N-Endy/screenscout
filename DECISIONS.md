# Architecture & Product Decisions

## 2026-11-26 — Phase 1 & 2 Decisions
- **Target Launch & Scope:** Scope B tightened for a live Lagos MVP before **December 18, 2026** (*Avengers: Doomsday* release). Multi-city schema (`cities` table) built from Day 1, seeded initially with Lagos (`NGN`, `Africa/Lagos`).
- **Business Boundary:** Aggregator only—no ticket checkout or payments. All bookings redirect to official cinema websites via tracked outbound links (`/go/{showtimeId}`) with hostname allowlist validation.
- **Data Acquisition Strategy:** Zero paid third-party APIs. Start with modular, polite, rate-limited `ICinemaConnector` adapters reading public Lagos cinema pages (starting with Reach Cinema portals, Filmhouse, Genesis, Silverbird/Viva/EbonyLife), while exploring zero-cost official feeds (e.g., Syticks MERPI if terms allow read-only aggregation). Never bypass CAPTCHAs or anti-bot gates.
- **Availability Granularity:** Showtime-level availability (`Available`, `Limited`, `SoldOut`, `Unknown`) rather than deep seat-map polling.
- **Infrastructure (Railway):** Single 3-service deployment on Railway (`web` Next.js, `api` ASP.NET Core .NET 10 + embedded Hangfire worker backed by `Hangfire.PostgreSql`, and `postgres`). Avoid Redis in MVP by using `IMemoryCache` + PostgreSQL.
- **Alerts Strategy:** Free, no-login **"Notify Me"** subscriptions supporting both **PWA Web Push (VAPID)** and **Email** fallback (no paid SMS/WhatsApp in MVP).
- **Data Honesty:** Prices stored in integer Kobo (`price_kobo`, nullable), paired with `price_kind` (to distinguish base tickets vs mandatory combos/fees) and `last_verified_at` freshness badges.
