"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import {
  ArrowLeft,
  Bell,
  Check,
  Clock,
  ExternalLink,
  Flag,
  List,
  Map as MapIcon,
  MapPin,
  Navigation,
  Share2,
} from "lucide-react";
import { CinemaMap } from "@/components/cinema-map";
import { MoviePoster } from "@/components/movie-poster";
import { MoviePriceHistory } from "@/components/movie-price-history";
import { NotifyMeModal } from "@/components/notify-me-modal";
import { ReportIssueModal } from "@/components/report-issue-modal";
import { AvailabilityBadge, FreshnessBadge } from "@/components/status-badges";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { fetchCityMeta, fetchMovieDetail, getPublicApiBaseUrl } from "@/lib/api";
import { getCityDisplayName, withCityQuery } from "@/lib/cities";
import type { CityMetaDto, MovieDetailResponse } from "@/lib/types";
import {
  buildWhatsAppShareText,
  formatExperienceLabel,
  formatLocalDateChip,
  formatNaira,
  formatPriceKindLabel,
} from "@/lib/utils";

export function MovieShowtimesClient({
  slug,
  citySlug = "lagos",
  initialDetail,
  cityMeta,
}: {
  slug: string;
  citySlug?: string;
  initialDetail: MovieDetailResponse | null;
  cityMeta: CityMetaDto | null;
}) {
  const cityName = getCityDisplayName(citySlug);
  const [selectedDate, setSelectedDate] = useState<string>("");
  const [selectedArea, setSelectedArea] = useState<string>("");
  const [selectedFormat, setSelectedFormat] = useState<string>("");
  const [hideSoldOut, setHideSoldOut] = useState(false);
  const [sort, setSort] = useState<"price" | "distance" | "time">("price");
  const [viewMode, setViewMode] = useState<"list" | "map">("list");
  const [userLocation, setUserLocation] = useState<{
    lat: number;
    lng: number;
  } | null>(null);
  const [copiedShare, setCopiedShare] = useState(false);
  const [notifyOpen, setNotifyOpen] = useState(false);
  const [reportingShowtime, setReportingShowtime] = useState<{
    id: string;
    cinemaName: string;
    localTime: string;
  } | null>(null);

  const isDefaultFilters =
    !selectedDate &&
    !selectedArea &&
    !selectedFormat &&
    !hideSoldOut &&
    sort === "price" &&
    !userLocation;

  const metaQuery = useQuery({
    queryKey: ["city-meta", citySlug],
    queryFn: () => fetchCityMeta(citySlug),
    initialData: cityMeta ?? undefined,
    staleTime: 15 * 60 * 1000,
  });

  const query = useQuery({
    queryKey: [
      "movie-detail",
      slug,
      citySlug,
      selectedDate,
      selectedArea,
      selectedFormat,
      hideSoldOut,
      sort,
      userLocation?.lat,
      userLocation?.lng,
    ],
    queryFn: () =>
      fetchMovieDetail(slug, {
        city: citySlug,
        date: selectedDate || undefined,
        area: selectedArea || undefined,
        format: selectedFormat || undefined,
        hideSoldOut,
        sort,
        lat: userLocation?.lat,
        lng: userLocation?.lng,
      }),
    initialData: isDefaultFilters && initialDetail ? initialDetail : undefined,
  });

  const detail = query.data ?? initialDetail;
  if (!detail) {
    return (
      <div className="space-y-4">
        <Link
          href={withCityQuery("/", citySlug)}
          className="inline-flex items-center gap-1.5 text-xs font-medium text-zinc-600 hover:text-zinc-950"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          Back to all {cityName} movies
        </Link>
        {query.isError ? (
          <div className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-sm text-rose-800">
            Could not load movie showtimes. Check that the API is running and refresh.
          </div>
        ) : (
          <div className="h-48 animate-pulse rounded-2xl border border-zinc-200 bg-white" />
        )}
      </div>
    );
  }

  const showtimes = detail.showtimes;
  const tierBreakdown = detail.tierBreakdown ?? [];
  const formats = Array.from(
    new Set((initialDetail ?? detail).showtimes.map((s) => s.format).filter(Boolean))
  );
  const resolvedMeta = metaQuery.data ?? cityMeta;
  const apiBase = getPublicApiBaseUrl();

  function requestGeo() {
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition((pos) => {
      setUserLocation({
        lat: Number(pos.coords.latitude.toFixed(5)),
        lng: Number(pos.coords.longitude.toFixed(5)),
      });
      setSort("distance");
    });
  }

  async function handleShare() {
    if (!detail) return;
    const url = typeof window !== "undefined" ? window.location.href : undefined;
    const text = buildWhatsAppShareText(detail.movie.title, showtimes, url);

    if (typeof navigator !== "undefined" && navigator.clipboard) {
      try {
        await navigator.clipboard.writeText(text);
        setCopiedShare(true);
        setTimeout(() => setCopiedShare(false), 2500);
      } catch {
        // Fallback to WhatsApp link below
      }
    }

    if (typeof window !== "undefined") {
      window.open(
        `https://wa.me/?text=${encodeURIComponent(text)}`,
        "_blank",
        "noopener,noreferrer"
      );
    }
  }

  const mapPins = detail.cinemasSummary.map((c) => ({
    id: c.id,
    slug: c.slug,
    name: c.name,
    areaName: c.area.name,
    latitude: c.latitude,
    longitude: c.longitude,
    label:
      c.lowestPriceKobo !== null
        ? formatNaira(c.lowestPriceKobo)
        : `${c.showtimeCount} shows`,
    available: c.hasAvailable,
    subtitle: `${c.showtimeCount} showtime${c.showtimeCount === 1 ? "" : "s"}`,
  }));

  return (
    <div className="space-y-5">
      <Link
        href={withCityQuery("/", citySlug)}
        className="inline-flex items-center gap-1.5 text-xs font-medium text-zinc-600 hover:text-zinc-950"
      >
        <ArrowLeft className="h-3.5 w-3.5" />
        Back to all {cityName} movies
      </Link>

      {/* Movie Header Card */}
      <section className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs sm:p-6">
        <div className="flex gap-4">
          <MoviePoster
            src={detail.movie.posterUrl}
            title={detail.movie.title}
            className="h-32 w-24 shrink-0 rounded-xl sm:h-40 sm:w-28"
          />
          <div className="min-w-0 flex-1">
            <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
              {detail.movie.title}
            </h1>
            <div className="mt-2 flex flex-wrap items-center gap-2 text-xs text-zinc-600">
              {detail.movie.runtimeMinutes && (
                <span className="inline-flex items-center gap-1">
                  <Clock className="h-3.5 w-3.5" />
                  {detail.movie.runtimeMinutes} mins
                </span>
              )}
              {formats.map((f) => (
                <Badge key={f} variant="secondary">
                  {f}
                </Badge>
              ))}
              <span>
                {detail.cinemasSummary.length} {cityName} cinema
                {detail.cinemasSummary.length === 1 ? "" : "s"}
              </span>
            </div>

            <div className="mt-4 flex flex-wrap gap-2">
              <Button size="sm" onClick={() => setNotifyOpen(true)}>
                <Bell className="h-3.5 w-3.5" />
                Notify me
              </Button>
              <Button variant="outline" size="sm" onClick={requestGeo}>
                <Navigation className="h-3.5 w-3.5" />
                {userLocation ? "Distance active" : "Use my location"}
              </Button>
              <Button variant="outline" size="sm" onClick={handleShare}>
                {copiedShare ? (
                  <Check className="h-3.5 w-3.5 text-emerald-700" />
                ) : (
                  <Share2 className="h-3.5 w-3.5" />
                )}
                {copiedShare ? "Copied & opened WhatsApp" : "Share to WhatsApp"}
              </Button>
            </div>
          </div>
        </div>

        {/* Filters */}
        <div className="mt-5 space-y-3 border-t border-zinc-100 pt-4">
          {detail.availableDates.length > 0 && (
            <div className="flex gap-1.5 overflow-x-auto pb-1">
              <button
                type="button"
                onClick={() => setSelectedDate("")}
                className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium ${
                  selectedDate === ""
                    ? "border-zinc-900 bg-zinc-900 text-white"
                    : "border-zinc-200 bg-white text-zinc-700"
                }`}
              >
                All dates
              </button>
              {detail.availableDates.map((d) => (
                <button
                  key={d}
                  type="button"
                  onClick={() => setSelectedDate(selectedDate === d ? "" : d)}
                  className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium ${
                    selectedDate === d
                      ? "border-zinc-900 bg-zinc-900 text-white"
                      : "border-zinc-200 bg-white text-zinc-700"
                  }`}
                >
                  {formatLocalDateChip(d)}
                </button>
              ))}
            </div>
          )}

          <div className="flex flex-wrap items-center justify-between gap-2">
            <div className="flex flex-wrap items-center gap-1.5">
              <select
                aria-label={`Filter by ${cityName} area`}
                value={selectedArea}
                onChange={(e) => setSelectedArea(e.target.value)}
                className="h-8 rounded-lg border border-zinc-200 bg-white px-2.5 text-xs font-medium text-zinc-800"
              >
                <option value="">All {cityName} areas</option>
                {(resolvedMeta?.areas ?? []).map((a) => (
                  <option key={a.slug} value={a.slug}>
                    {a.name}
                  </option>
                ))}
              </select>

              {formats.length > 1 && (
                <select
                  aria-label="Filter by format"
                  value={selectedFormat}
                  onChange={(e) => setSelectedFormat(e.target.value)}
                  className="h-8 rounded-lg border border-zinc-200 bg-white px-2.5 text-xs font-medium text-zinc-800"
                >
                  <option value="">All formats</option>
                  {formats.map((f) => (
                    <option key={f} value={f}>
                      {f}
                    </option>
                  ))}
                </select>
              )}

              <label className="ml-1 inline-flex items-center gap-1.5 text-xs text-zinc-700 cursor-pointer">
                <input
                  type="checkbox"
                  checked={hideSoldOut}
                  onChange={(e) => setHideSoldOut(e.target.checked)}
                  className="rounded border-zinc-300"
                />
                Available only
              </label>
            </div>

            <div className="flex items-center gap-1.5">
              <select
                aria-label="Sort showtimes"
                value={sort}
                onChange={(e) =>
                  setSort(e.target.value as "price" | "distance" | "time")
                }
                className="h-8 rounded-lg border border-zinc-200 bg-white px-2.5 text-xs font-medium text-zinc-800"
              >
                <option value="price">Cheapest first</option>
                <option value="time">Earliest first</option>
                <option value="distance" disabled={!userLocation}>
                  {userLocation ? "Nearest first" : "Nearest (enable location)"}
                </option>
              </select>

              <div className="inline-flex rounded-lg border border-zinc-200 bg-white p-0.5">
                <button
                  type="button"
                  onClick={() => setViewMode("list")}
                  aria-label="List view"
                  className={`rounded-md p-1.5 ${
                    viewMode === "list"
                      ? "bg-zinc-900 text-white"
                      : "text-zinc-600"
                  }`}
                >
                  <List className="h-3.5 w-3.5" />
                </button>
                <button
                  type="button"
                  onClick={() => setViewMode("map")}
                  aria-label="Map view"
                  className={`rounded-md p-1.5 ${
                    viewMode === "map"
                      ? "bg-zinc-900 text-white"
                      : "text-zinc-600"
                  }`}
                >
                  <MapIcon className="h-3.5 w-3.5" />
                </button>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* Seat-Tier & Format Pricing Breakdown */}
      {tierBreakdown.length > 0 && (
        <section
          aria-label="Formats and seat tiers"
          className="rounded-2xl border border-zinc-200 bg-white p-3.5 shadow-xs sm:p-4"
        >
          <div className="mb-2 flex items-center justify-between">
            <h2 className="text-xs font-semibold uppercase tracking-wide text-zinc-600">
              Format &amp; Seat-Tier Breakdown
            </h2>
            {selectedFormat && (
              <button
                type="button"
                onClick={() => setSelectedFormat("")}
                className="text-xs font-medium text-zinc-600 underline hover:text-zinc-950"
              >
                Clear tier filter
              </button>
            )}
          </div>
          <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-4">
            {tierBreakdown.map((tier) => {
              const filterToken = tier.seatTier || tier.format;
              const active =
                selectedFormat.toLowerCase() === filterToken.toLowerCase();
              const priceLabel =
                tier.lowestPriceKobo !== null
                  ? tier.highestPriceKobo !== null &&
                    tier.highestPriceKobo > tier.lowestPriceKobo
                    ? `${formatNaira(tier.lowestPriceKobo)} – ${formatNaira(tier.highestPriceKobo)}`
                    : `From ${formatNaira(tier.lowestPriceKobo)}`
                  : "Price on site";

              return (
                <button
                  key={`${tier.format}-${tier.seatTier ?? "std"}`}
                  type="button"
                  onClick={() =>
                    setSelectedFormat(active ? "" : filterToken)
                  }
                  className={`flex items-center justify-between gap-2 rounded-xl border px-3 py-2 text-left transition-colors ${
                    active
                      ? "border-zinc-900 bg-zinc-900 text-white"
                      : "border-zinc-200 bg-zinc-50/70 text-zinc-900 hover:border-zinc-400"
                  }`}
                >
                  <div className="min-w-0">
                    <div className="text-xs font-bold">
                      {formatExperienceLabel(tier.format, tier.seatTier)}
                    </div>
                    <div
                      className={`text-[11px] ${
                        active ? "text-zinc-300" : "text-zinc-500"
                      }`}
                    >
                      {tier.availableCount} avail · {tier.showtimeCount} show
                      {tier.showtimeCount === 1 ? "" : "s"}
                    </div>
                  </div>
                  <div
                    className={`shrink-0 text-xs font-semibold ${
                      active ? "text-emerald-300" : "text-emerald-800"
                    }`}
                  >
                    {priceLabel}
                  </div>
                </button>
              );
            })}
          </div>
        </section>
      )}

      {/* Results */}
      {viewMode === "map" ? (
        <CinemaMap pins={mapPins} userLocation={userLocation} heightClass="h-[420px]" />
      ) : showtimes.length === 0 ? (
        <div className="rounded-2xl border border-zinc-200 bg-white p-8 text-center">
          <p className="text-sm font-semibold text-zinc-900">
            No showtimes listed yet for those filters.
          </p>
          <p className="mt-1 text-xs text-zinc-500">
            Cinemas release weekly schedules in batches — set a free alert and we&apos;ll ping you when tickets go live.
          </p>
          <Button className="mt-4" size="sm" onClick={() => setNotifyOpen(true)}>
            <Bell className="h-3.5 w-3.5" />
            Notify me when tickets drop
          </Button>
        </div>
      ) : (
        <div className="space-y-2.5">
          {showtimes.map((s) => (
            <article
              key={s.id}
              className="flex flex-col gap-3 rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs sm:flex-row sm:items-center sm:justify-between"
            >
              <div className="min-w-0 space-y-1.5">
                <div className="flex flex-wrap items-center gap-2">
                  <Link
                    href={`/cinemas/${s.cinema.slug}`}
                    className="text-sm font-bold text-zinc-950 hover:underline"
                  >
                    {s.cinema.name}
                  </Link>
                  <Badge variant="outline" className="text-[11px]">
                    <MapPin className="mr-1 h-3 w-3" />
                    {s.cinema.area.name}
                  </Badge>
                  {s.distanceKm !== null && (
                    <span className="text-xs text-zinc-500">
                      {s.distanceKm} km
                    </span>
                  )}
                </div>

                <div className="flex flex-wrap items-center gap-2">
                  <span className="rounded-lg bg-zinc-100 px-2.5 py-1 text-xs font-bold text-zinc-900">
                    {formatLocalDateChip(s.localDate)} · {s.localTime} WAT
                  </span>
                  <Badge variant="secondary">
                    {formatExperienceLabel(s.format, s.seatTier)}
                  </Badge>
                  <AvailabilityBadge status={s.availabilityStatus} />
                </div>

                <div className="flex flex-wrap items-center gap-3">
                  <FreshnessBadge freshness={s.freshness} />
                  <button
                    type="button"
                    onClick={() =>
                      setReportingShowtime({
                        id: s.id,
                        cinemaName: s.cinema.name,
                        localTime: s.localTime,
                      })
                    }
                    className="inline-flex items-center gap-1 text-xs text-zinc-500 hover:text-zinc-900 cursor-pointer"
                  >
                    <Flag className="h-3 w-3" />
                    Report issue
                  </button>
                </div>
              </div>

              <div className="flex items-center justify-between gap-3 border-t border-zinc-100 pt-2.5 sm:border-t-0 sm:pt-0 sm:justify-end">
                <div className="text-left sm:text-right">
                  <div className="text-base font-bold text-zinc-950">
                    {formatNaira(s.priceKobo)}
                  </div>
                  <div className="text-[11px] text-zinc-500">
                    {formatPriceKindLabel(s.priceKind)}
                  </div>
                </div>

                <a
                  href={`${apiBase}${s.goPath}`}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="inline-flex h-10 items-center gap-1.5 rounded-xl bg-zinc-900 px-4 text-xs font-semibold text-white hover:bg-zinc-800 shrink-0"
                >
                  Book on site
                  <ExternalLink className="h-3.5 w-3.5" />
                </a>
              </div>
            </article>
          ))}
        </div>
      )}

      {reportingShowtime && (
        <ReportIssueModal
          showtimeId={reportingShowtime.id}
          cinemaName={reportingShowtime.cinemaName}
          localTime={reportingShowtime.localTime}
          onClose={() => setReportingShowtime(null)}
        />
      )}

      {notifyOpen && (
        <NotifyMeModal
          citySlug={citySlug}
          movieId={detail.movie.id}
          movieSlug={detail.movie.slug}
          movieTitle={detail.movie.title}
          areas={resolvedMeta?.areas ?? []}
          onClose={() => setNotifyOpen(false)}
        />
      )}

      <MoviePriceHistory slug={slug} citySlug={citySlug} />
    </div>
  );
}
