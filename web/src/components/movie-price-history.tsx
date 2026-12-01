"use client";

import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { ChevronDown, ChevronUp, TrendingDown } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { fetchMoviePriceHistory } from "@/lib/api";
import { getCityDisplayName } from "@/lib/cities";
import { formatExperienceLabel, formatNaira } from "@/lib/utils";

export function MoviePriceHistory({
  slug,
  citySlug = "lagos",
}: {
  slug: string;
  citySlug?: string;
}) {
  const [expanded, setExpanded] = useState(false);
  const cityName = getCityDisplayName(citySlug);

  const query = useQuery({
    queryKey: ["movie-price-history", slug, citySlug],
    queryFn: () => fetchMoviePriceHistory(slug, citySlug),
    staleTime: 5 * 60 * 1000,
  });

  const data = query.data;
  const snapshots = data?.snapshots ?? [];
  const summary = data?.summary;

  const points = [...snapshots]
    .filter((s) => s.priceKobo !== null)
    .reverse()
    .slice(-20);

  const sparklinePath = (() => {
    if (points.length < 2) return null;
    const prices = points.map((p) => p.priceKobo as number);
    const min = Math.min(...prices);
    const max = Math.max(...prices);
    const span = Math.max(1, max - min);
    const w = 280;
    const h = 48;
    return prices
      .map((val, idx) => {
        const x = (idx / (prices.length - 1)) * w;
        const y = h - 6 - ((val - min) / span) * (h - 12);
        return `${idx === 0 ? "M" : "L"}${x.toFixed(1)},${y.toFixed(1)}`;
      })
      .join(" ");
  })();

  return (
    <section
      aria-label="Price history"
      className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs"
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          <TrendingDown className="h-4 w-4 text-emerald-700" />
          <h2 className="text-sm font-semibold text-zinc-900">
            Price History ({cityName})
          </h2>
          {summary && summary.snapshotCount > 0 && (
            <Badge variant="secondary" className="text-[11px]">
              {summary.snapshotCount} snapshot{summary.snapshotCount === 1 ? "" : "s"}
            </Badge>
          )}
        </div>

        <div className="flex items-center gap-3 text-xs">
          {summary && summary.minPriceKobo !== null && summary.maxPriceKobo !== null && (
            <span className="font-medium text-zinc-700">
              Range:{" "}
              <strong className="text-zinc-950">
                {formatNaira(summary.minPriceKobo)}
              </strong>
              {summary.maxPriceKobo !== summary.minPriceKobo &&
                ` – ${formatNaira(summary.maxPriceKobo)}`}
            </span>
          )}
          {snapshots.length > 0 && (
            <button
              type="button"
              onClick={() => setExpanded((v) => !v)}
              className="inline-flex items-center gap-1 font-medium text-zinc-600 hover:text-zinc-950"
            >
              {expanded ? (
                <>
                  Hide log <ChevronUp className="h-3.5 w-3.5" />
                </>
              ) : (
                <>
                  View log <ChevronDown className="h-3.5 w-3.5" />
                </>
              )}
            </button>
          )}
        </div>
      </div>

      {query.isLoading ? (
        <div className="mt-3 h-10 animate-pulse rounded-xl bg-zinc-100" />
      ) : snapshots.length === 0 ? (
        <p className="mt-2 text-xs text-zinc-500">
          No historical Naira price snapshots recorded in {cityName} yet — cinemas without inline prices show &ldquo;Price on cinema site&rdquo;.
        </p>
      ) : (
        <div className="mt-3 space-y-3">
          {sparklinePath && (
            <div className="rounded-xl border border-zinc-100 bg-zinc-50 p-2.5">
              <svg
                viewBox="0 0 280 48"
                className="h-12 w-full overflow-visible"
                role="img"
                aria-label="Ticket price trend line"
              >
                <path
                  d={sparklinePath}
                  fill="none"
                  stroke="#047857"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>
            </div>
          )}

          {expanded && (
            <div className="divide-y divide-zinc-100 rounded-xl border border-zinc-200">
              {snapshots.slice(0, 12).map((s, idx) => (
                <div
                  key={`${s.showtimeId}-${s.capturedAt}-${idx}`}
                  className="flex items-center justify-between gap-2 px-3 py-2 text-xs"
                >
                  <div className="min-w-0">
                    <p className="truncate font-medium text-zinc-900">
                      {s.cinemaName}
                    </p>
                    <p className="text-[11px] text-zinc-500">
                      {formatExperienceLabel(s.format, s.seatTier)} ·{" "}
                      {new Date(s.capturedAt).toLocaleString("en-NG", {
                        timeZone: "Africa/Lagos",
                        month: "short",
                        day: "numeric",
                        hour: "2-digit",
                        minute: "2-digit",
                      })}{" "}
                      WAT
                    </p>
                  </div>
                  <span className="shrink-0 font-semibold text-zinc-950">
                    {formatNaira(s.priceKobo)}
                  </span>
                </div>
              ))}
            </div>
          )}
        </div>
      )}
    </section>
  );
}
