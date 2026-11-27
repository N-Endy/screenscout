"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { ArrowLeft, ExternalLink, Flag, MapPin, Tag } from "lucide-react";
import { CinemaMap } from "@/components/cinema-map";
import { MoviePoster } from "@/components/movie-poster";
import { PublishedPriceTiersGrid } from "@/components/price-tiers-strip";
import { ReportIssueModal } from "@/components/report-issue-modal";
import { AvailabilityBadge, FreshnessBadge } from "@/components/status-badges";
import { Badge } from "@/components/ui/badge";
import { fetchCinemaDetail, getPublicApiBaseUrl } from "@/lib/api";
import type { CinemaDetailResponse } from "@/lib/types";
import {
  formatExperienceLabel,
  formatLocalDateChip,
  formatNaira,
  formatPriceKindLabel,
} from "@/lib/utils";

export function CinemaDetailClient({
  slug,
  initialDetail,
}: {
  slug: string;
  initialDetail: CinemaDetailResponse | null;
}) {
  const [selectedDate, setSelectedDate] = useState("");
  const [reportingShowtime, setReportingShowtime] = useState<{
    id: string;
    cinemaName: string;
    localTime: string;
  } | null>(null);

  const query = useQuery({
    queryKey: ["cinema-detail", slug, selectedDate],
    queryFn: () =>
      fetchCinemaDetail(slug, { date: selectedDate || undefined }),
    initialData: !selectedDate && initialDetail ? initialDetail : undefined,
  });

  const detail = query.data ?? initialDetail;
  if (!detail) {
    return (
      <div className="space-y-4">
        <Link
          href="/cinemas"
          className="inline-flex items-center gap-1.5 text-xs font-medium text-zinc-600 hover:text-zinc-950"
        >
          <ArrowLeft className="h-3.5 w-3.5" />
          All Lagos cinemas
        </Link>
        {query.isError ? (
          <div className="rounded-2xl border border-rose-200 bg-rose-50 p-6 text-sm text-rose-800">
            Could not load cinema details. Check that the API is running and refresh.
          </div>
        ) : (
          <div className="h-48 animate-pulse rounded-2xl border border-zinc-200 bg-white" />
        )}
      </div>
    );
  }
  const { cinema, showtimes } = detail;
  const priceTiers = detail.priceTiers ?? [];
  const tierBreakdown = detail.tierBreakdown ?? [];
  const apiBase = getPublicApiBaseUrl();

  const groupedByMovie = (() => {
    const map = new Map<
      string,
      {
        movie: CinemaDetailResponse["showtimes"][number]["movie"];
        items: CinemaDetailResponse["showtimes"];
      }
    >();
    for (const s of showtimes) {
      const entry = map.get(s.movie.id);
      if (!entry) {
        map.set(s.movie.id, { movie: s.movie, items: [s] });
      } else {
        entry.items.push(s);
      }
    }
    return Array.from(map.values());
  })();

  const mapsUrl = `https://www.google.com/maps/search/?api=1&query=${cinema.latitude},${cinema.longitude}`;

  return (
    <div className="space-y-5">
      <Link
        href="/cinemas"
        className="inline-flex items-center gap-1.5 text-xs font-medium text-zinc-600 hover:text-zinc-950"
      >
        <ArrowLeft className="h-3.5 w-3.5" />
        All Lagos cinemas
      </Link>

      <section className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs sm:p-6">
        <div className="flex flex-col gap-4 md:flex-row md:justify-between">
          <div className="space-y-2 md:max-w-xl">
            <div className="flex flex-wrap items-center gap-2">
              <Badge variant="outline">{cinema.chainName}</Badge>
              <Badge variant="secondary">{cinema.area.name}</Badge>
            </div>
            <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
              {cinema.name}
            </h1>
            <p className="flex items-start gap-1.5 text-xs text-zinc-600 sm:text-sm">
              <MapPin className="h-4 w-4 shrink-0 text-zinc-400 mt-0.5" />
              <span>{cinema.address}</span>
            </p>

            {priceTiers.length === 0 && cinema.promoNotes && (
              <div className="flex items-start gap-2 rounded-xl border border-emerald-200 bg-emerald-50 p-3 text-xs text-emerald-950">
                <Tag className="h-4 w-4 shrink-0 text-emerald-700 mt-0.5" />
                <div>
                  <span className="font-semibold">Published Pricing &amp; Promos: </span>
                  {cinema.promoNotes}
                </div>
              </div>
            )}

            <div className="flex flex-wrap gap-2 pt-1">
              <a
                href={mapsUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="inline-flex h-9 items-center gap-1.5 rounded-xl border border-zinc-200 bg-white px-3 text-xs font-medium text-zinc-800 hover:bg-zinc-50"
              >
                Directions
                <ExternalLink className="h-3.5 w-3.5" />
              </a>
              <a
                href={cinema.bookingBaseUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="inline-flex h-9 items-center gap-1.5 rounded-xl bg-zinc-900 px-3.5 text-xs font-semibold text-white hover:bg-zinc-800"
              >
                Official cinema site
                <ExternalLink className="h-3.5 w-3.5" />
              </a>
            </div>
          </div>

          <div className="w-full md:w-72 shrink-0">
            <CinemaMap
              heightClass="h-[190px]"
              pins={[
                {
                  id: cinema.id,
                  slug: cinema.slug,
                  name: cinema.name,
                  areaName: cinema.area.name,
                  latitude: cinema.latitude,
                  longitude: cinema.longitude,
                  label: cinema.chainName,
                  available: showtimes.length > 0,
                },
              ]}
            />
          </div>
        </div>

        {priceTiers.length > 0 && (
          <div className="mt-4 border-t border-zinc-100 pt-4">
            <PublishedPriceTiersGrid tiers={priceTiers} />
          </div>
        )}

        {tierBreakdown.length > 0 && (
          <div className="mt-4 flex flex-wrap items-center gap-2 border-t border-zinc-100 pt-4">
            <span className="text-xs font-semibold text-zinc-600">
              Experiences listed:
            </span>
            {tierBreakdown.map((t) => (
              <Badge
                key={`${t.format}-${t.seatTier ?? "std"}`}
                variant="outline"
                className="text-xs"
              >
                {formatExperienceLabel(t.format, t.seatTier)} · {t.showtimeCount} show
                {t.showtimeCount === 1 ? "" : "s"}
                {t.lowestPriceKobo !== null
                  ? ` (${formatNaira(t.lowestPriceKobo)})`
                  : ""}
              </Badge>
            ))}
          </div>
        )}

        {detail.availableDates.length > 0 && (
          <div className="mt-4 flex gap-1.5 overflow-x-auto border-t border-zinc-100 pt-4 pb-1">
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
      </section>

      {groupedByMovie.length === 0 ? (
        <div className="rounded-2xl border border-zinc-200 bg-white p-8 text-center">
          <p className="text-sm font-semibold text-zinc-900">
            No live showtimes ingested for this cinema yet.
          </p>
          <p className="mt-1 text-xs text-zinc-500">
            Price on cinema site — check the official cinema website above for live ticket prices and showtimes.
          </p>
        </div>
      ) : (
        <div className="space-y-4">
          {groupedByMovie.map(({ movie, items }) => (
            <section
              key={movie.id}
              className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs"
            >
              <div className="flex items-center gap-3 border-b border-zinc-100 pb-3">
                <MoviePoster
                  src={movie.posterUrl}
                  title={movie.title}
                  className="h-16 w-12 shrink-0 rounded-lg"
                />
                <div>
                  <Link
                    href={`/movies/${movie.slug}`}
                    className="text-base font-bold text-zinc-950 hover:underline"
                  >
                    {movie.title}
                  </Link>
                  <p className="text-xs text-zinc-500">
                    {items.length} screening{items.length === 1 ? "" : "s"}
                    {movie.runtimeMinutes ? ` · ${movie.runtimeMinutes} mins` : ""}
                  </p>
                </div>
              </div>

              <div className="mt-3 space-y-2">
                {items.map((s) => (
                  <div
                    key={s.id}
                    className="flex flex-col gap-2 rounded-xl border border-zinc-100 bg-zinc-50 p-3 sm:flex-row sm:items-center sm:justify-between"
                  >
                    <div className="space-y-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="text-xs font-bold text-zinc-950">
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
                              cinemaName: cinema.name,
                              localTime: s.localTime,
                            })
                          }
                          className="inline-flex items-center gap-1 text-xs text-zinc-500 hover:text-zinc-900 cursor-pointer"
                        >
                          <Flag className="h-3 w-3" />
                          Report
                        </button>
                      </div>
                    </div>

                    <div className="flex items-center justify-between gap-3 sm:justify-end">
                      <div className="text-left sm:text-right">
                        <div className="text-sm font-bold text-zinc-950">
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
                        className="inline-flex h-9 items-center gap-1 rounded-xl bg-zinc-900 px-3 text-xs font-semibold text-white hover:bg-zinc-800 shrink-0"
                      >
                        Book
                        <ExternalLink className="h-3.5 w-3.5" />
                      </a>
                    </div>
                  </div>
                ))}
              </div>
            </section>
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
    </div>
  );
}
