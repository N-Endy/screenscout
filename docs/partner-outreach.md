# ScreenScout — Cinema & Ticketing Partner Outreach Guide

**Goal:** Obtain read-only, authorized schedule & Naira pricing feeds for **Filmhouse**, **Ozone**, **Sky**, **EbonyLife**, and **Viva** before the *Avengers: Doomsday* release (**Dec 18, 2026**).

## Positioning (Why Cinemas Say Yes)
- **Zero ticket reselling:** ScreenScout never touches payments, QR codes, or checkout. Every `"Book"` link (`https://screenscout-api.up.railway.app/go/{showtimeId}`) sends high-intent Lagos moviegoers straight to the cinema's official checkout page.
- **Extra incremental demand:** Moviegoers searching by area (`Lekki / Ajah`, `VI / Ikoyi`, `Ikeja / Maryland`, `Yaba / Surulere`, `Festac`), budget, or *Avengers: Doomsday* seat availability discover screenings near them.
- **Low load / read-only:** Polled once per hour during Lagos hours (`08:00–23:59 WAT`) with explicit caching (`IMemoryCache` + `HTTP` cache headers).

---

## Template 1: Syticks MERPI / Aggregator API Inquiry
**Subject:** Read-Only Cinema Schedule Feed Inquiry — ScreenScout Lagos (`screenscout.up.railway.app`)

Hello Syticks Team,

I'm building **ScreenScout** ([https://screenscout.up.railway.app](https://screenscout.up.railway.app)), a mobile-first Lagos movie showtime and ticket discovery web app ahead of *Avengers: Doomsday* (Dec 18).

We **do not** sell tickets or handle checkout—every listing links directly out to official cinema/ticketing booking pages to drive incremental ticket buyers.

Do you offer a **read-only MERPI / partner feed** for Lagos showtimes and ticket pricing where outbound booking links route users directly to your checkout? Happy to share traffic/outbound click metrics and keep polling lightweight (hourly).

Thanks,  
Nnamdi Okafor  
ScreenScout Lagos  
`screenscoutlagos@gmail.com`

---

## Template 2: Cinema Chain Direct Feed Request (Filmhouse / EbonyLife / Viva / Genesis)
**Subject:** Driving Direct Moviegoer Bookings to [Cinema Name] — Lightweight Showtime Feed Request

Hello [Cinema Name] Partnerships / Digital Team,

I run **ScreenScout** ([https://screenscout.up.railway.app](https://screenscout.up.railway.app)), a free mobile-first showtime & price-comparison guide for Lagos moviegoers—especially useful for finding nearby screenings by Lekki, VI, Ikeja, Yaba/Surulere, or Festac.

Right now, [Cinema Name]'s Lagos branches are featured on our Lagos cinema directory, and we want to make sure your **live showtimes, formats (IMAX/VIP/2D), and official Naira ticket prices** appear accurately before the December *Avengers: Doomsday* rush.

- **How it benefits [Cinema Name]:** Zero commission or checkout interception—every `"Book on site"` button sends users directly to your official checkout URL (`utm`/referrer tracked).
- **What we need:** Access to a read-only JSON/XML schedule endpoint (or permission + API key for your existing public web widget feed) polled at most once per hour.

If there's a technical or partnerships contact I should speak with, I'd be glad to connect this week.

Best regards,  
Nnamdi Okafor  
ScreenScout Lagos  
`screenscoutlagos@gmail.com`

---

## Template 3: Ticketing Platform / Reach Cinema Inquiry (Ozone Yaba & Sky Sangotedo)
**Subject:** Read-Only Showtime Feed Permission for Lagos Cinemas on Reach Cinema

Hello Reach Cinema Team,

I'm building **ScreenScout** ([https://screenscout.up.railway.app](https://screenscout.up.railway.app)), a Lagos moviegoer showtime finder that links users directly to official cinema booking portals (no reselling, no ticket markup).

We'd love to feature live showtimes and official checkout links for Lagos cinemas hosted on Reach Cinema (**Ozone Cinemas Yaba** and **Sky Cinemas Sangotedo**). Could we request a read-only API token or authorized JSON endpoint (polled hourly) with direct referral links back to `*.reachcinema.io`?

Best,  
Nnamdi Okafor  
`screenscoutlagos@gmail.com`

---

## Outreach Tracker
| Partner / Chain | Branches Covered | Contact Channel | Status | Notes |
| :--- | :--- | :--- | :--- | :--- |
| **Syticks (MERPI)** | Multi-chain Lagos | Partner / Dev email | Pending outreach | Single read-only feed opportunity |
| **Filmhouse** | Lekki IMAX, Landmark VI, Circle Mall, Surulere | `filmhouseng.com` partnerships | Pending outreach | Promo price tiers live; `cinesync` API returns `403` |
| **Reach Cinema** | Ozone Yaba, Sky Sangotedo | Reach support / partner | Pending outreach | `api.reachcinema.io` returns `401` |
| **EbonyLife Cinemas** | Victoria Island | EbonyLife Place digital team | Pending outreach | FusionIntel API requires Bearer token (`401`) |
| **Viva Cinemas** | Ikeja, The Palms Lekki | `vivacinemas.com` contact | Pending outreach | Veezi portal returns `403` |
| **Genesis Cinemas** | Maryland, Festac, Purple Lekki | `genesiscinemas.com` | Showtimes live | Ask for optional Naira ticket-price feed/page |
