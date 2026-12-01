"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { BarChart3, ExternalLink, MousePointerClick } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { fetchOutboundAnalytics } from "@/lib/api";
import { getCityDisplayName, withCityQuery } from "@/lib/cities";
import type { OutboundAnalyticsResponse } from "@/lib/types";

export function OutboundAnalyticsClient({
  citySlug = "lagos",
  initialData,
}: {
  citySlug?: string;
  initialData: OutboundAnalyticsResponse | null;
}) {
  const [days, setDays] = useState<7 | 30 | 90>(30);
  const [scopeAllCities, setScopeAllCities] = useState(false);
  const cityName = getCityDisplayName(citySlug);
  const activeCity = scopeAllCities ? undefined : citySlug;

  const query = useQuery({
    queryKey: ["outbound-analytics", activeCity ?? "all", days],
    queryFn: () => fetchOutboundAnalytics({ city: activeCity, days }),
    initialData: !scopeAllCities && days === 30 && initialData ? initialData : undefined,
    staleTime: 2 * 60 * 1000,
  });

  const data = query.data;
  const maxChain = Math.max(1, ...(data?.byChain.map((c) => c.clicks) ?? [1]));

  return (
    <div className="space-y-5">
      <section className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs sm:p-6">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <div className="flex items-center gap-2">
              <BarChart3 className="h-5 w-5 text-zinc-800" />
              <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
                Outbound Booking Analytics
              </h1>
            </div>
            <p className="mt-1 text-xs text-zinc-600 sm:text-sm">
              Anonymized click cohorts sent to official cinema booking pages (zero personal data tracked).
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <div className="inline-flex rounded-lg border border-zinc-200 bg-zinc-50 p-0.5 text-xs">
              <button
                type="button"
                onClick={() => setScopeAllCities(false)}
                className={`rounded-md px-2.5 py-1 font-medium ${
                  !scopeAllCities
                    ? "bg-zinc-900 text-white"
                    : "text-zinc-600 hover:text-zinc-950"
                }`}
              >
                {cityName}
              </button>
              <button
                type="button"
                onClick={() => setScopeAllCities(true)}
                className={`rounded-md px-2.5 py-1 font-medium ${
                  scopeAllCities
                    ? "bg-zinc-900 text-white"
                    : "text-zinc-600 hover:text-zinc-950"
                }`}
              >
                All Nigeria
              </button>
            </div>

            <div className="inline-flex rounded-lg border border-zinc-200 bg-zinc-50 p-0.5 text-xs">
              {([7, 30, 90] as const).map((d) => (
                <button
                  key={d}
                  type="button"
                  onClick={() => setDays(d)}
                  className={`rounded-md px-2.5 py-1 font-medium ${
                    days === d
                      ? "bg-zinc-900 text-white"
                      : "text-zinc-600 hover:text-zinc-950"
                  }`}
                >
                  {d}d
                </button>
              ))}
            </div>
          </div>
        </div>
      </section>

      {query.isLoading && !data ? (
        <div className="h-48 animate-pulse rounded-2xl border border-zinc-200 bg-white" />
      ) : !data || data.totalClicks === 0 ? (
        <div className="rounded-2xl border border-zinc-200 bg-white p-8 text-center">
          <MousePointerClick className="mx-auto h-7 w-7 text-zinc-400" />
          <p className="mt-2 text-sm font-semibold text-zinc-900">
            No outbound booking clicks recorded in the last {days} days yet.
          </p>
          <p className="mt-1 text-xs text-zinc-500">
            Clicks on &ldquo;Book on site&rdquo; links will appear here grouped by chain, city, and format.
          </p>
        </div>
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          <section className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs space-y-3">
            <div className="flex items-center justify-between">
              <h2 className="text-sm font-semibold text-zinc-900">
                Clicks by Cinema Chain
              </h2>
              <Badge variant="secondary">{data.totalClicks} total</Badge>
            </div>
            <div className="space-y-2.5">
              {data.byChain.map((item) => (
                <div key={item.chainName} className="space-y-1">
                  <div className="flex justify-between text-xs">
                    <span className="font-medium text-zinc-800">{item.chainName}</span>
                    <span className="font-semibold text-zinc-950">{item.clicks}</span>
                  </div>
                  <div className="h-2 w-full overflow-hidden rounded-full bg-zinc-100">
                    <div
                      className="h-full rounded-full bg-emerald-600"
                      style={{ width: `${Math.max(4, (item.clicks / maxChain) * 100)}%` }}
                    />
                  </div>
                </div>
              ))}
            </div>
          </section>

          <section className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs space-y-3">
            <h2 className="text-sm font-semibold text-zinc-900">
              Top Cinemas &amp; Formats
            </h2>
            <div className="flex flex-wrap gap-1.5">
              {data.byFormat.map((f) => (
                <Badge key={f.format} variant="outline" className="text-xs">
                  {f.format}: {f.clicks}
                </Badge>
              ))}
            </div>
            <div className="divide-y divide-zinc-100 rounded-xl border border-zinc-200">
              {data.topCinemas.map((c) => (
                <Link
                  key={c.cinemaSlug}
                  href={withCityQuery(`/cinemas/${c.cinemaSlug}`, citySlug)}
                  className="flex items-center justify-between gap-2 px-3 py-2 text-xs hover:bg-zinc-50"
                >
                  <div className="min-w-0">
                    <p className="truncate font-medium text-zinc-900">{c.cinemaName}</p>
                    <p className="text-[11px] text-zinc-500">
                      {c.chainName} · {c.cityName}
                    </p>
                  </div>
                  <span className="inline-flex items-center gap-1 shrink-0 font-semibold text-zinc-950">
                    {c.clicks}
                    <ExternalLink className="h-3 w-3 text-zinc-400" />
                  </span>
                </Link>
              ))}
            </div>
          </section>
        </div>
      )}
    </div>
  );
}
