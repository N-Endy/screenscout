"use client";

import { useState } from "react";
import Link from "next/link";
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import {
  Clock,
  ExternalLink,
  List,
  Map as MapIcon,
  MapPin,
  Navigation,
  Search,
  Sparkles,
} from "lucide-react";
import { CinemaMap } from "@/components/cinema-map";
import { FormatFilterPills } from "@/components/format-filter-pills";
import { MoviePoster } from "@/components/movie-poster";
import { AvailabilityBadge, FreshnessBadge } from "@/components/status-badges";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  fetchCityMeta,
  fetchMovies,
  fetchShowtimesSearch,
  getPublicApiBaseUrl,
} from "@/lib/api";
import { getCityDisplayName, withCityQuery } from "@/lib/cities";
import type { CityMetaDto, MoviesListResponse } from "@/lib/types";
import {
  formatExperienceLabel,
  formatNaira,
  formatPriceKindLabel,
  formatUtcTimeLagos,
} from "@/lib/utils";

type ExplorerMode = "movies" | "tonight";
type SortOption = "price" | "distance" | "time";

export function HomeExplorer({
  citySlug = "lagos",
  initialMeta,
  initialMovies,
  initialError,
}: {
  citySlug?: string;
  initialMeta: CityMetaDto | null;
  initialMovies: MoviesListResponse | null;
  initialError?: string | null;
}) {
  const cityName = getCityDisplayName(citySlug);
  const [mode, setMode] = useState<ExplorerMode>("movies");
  const [searchInput, setSearchInput] = useState("");
  const [selectedArea, setSelectedArea] = useState<string>("");
  const [selectedFormat, setSelectedFormat] = useState<string>("");
  const [maxPriceNgn, setMaxPriceNgn] = useState<number | undefined>(undefined);
  const [hideSoldOut, setHideSoldOut] = useState(true);
  const [sort, setSort] = useState<SortOption>("price");
  const [viewMode, setViewMode] = useState<"list" | "map">("list");
  const [userLocation, setUserLocation] = useState<{
    lat: number;
    lng: number;
  } | null>(null);
  const [geoStatus, setGeoStatus] = useState<string>("");

  const metaQuery = useQuery({
    queryKey: ["city-meta", citySlug],
    queryFn: () => fetchCityMeta(citySlug),
    initialData: initialMeta ?? undefined,
    staleTime: 15 * 60 * 1000,
  });

  const areas = metaQuery.data?.areas ?? [];
  const formats = metaQuery.data?.formats ?? [];

  const moviesQuery = useQuery({
    queryKey: ["movies", citySlug, searchInput, selectedArea, selectedFormat],
    queryFn: () =>
      fetchMovies({
        city: citySlug,
        q: searchInput.trim() || undefined,
        area: selectedArea || undefined,
        format: selectedFormat || undefined,
        pageSize: 30,
      }),
    initialData:
      !searchInput && !selectedArea && !selectedFormat && initialMovies
        ? initialMovies
        : undefined,
    placeholderData: keepPreviousData,
    enabled: mode === "movies",
  });

  const tonightQuery = useQuery({
    queryKey: [
      "showtimes-search",
      citySlug,
      searchInput,
      selectedArea,
      selectedFormat,
      maxPriceNgn,
      hideSoldOut,
      sort,
      userLocation?.lat,
      userLocation?.lng,
    ],
    queryFn: () =>
      fetchShowtimesSearch({
        city: citySlug,
        q: searchInput.trim() || undefined,
        area: selectedArea || undefined,
        format: selectedFormat || undefined,
        maxPriceNgn,
        hideSoldOut,
        sort,
        lat: userLocation?.lat,
        lng: userLocation?.lng,
        pageSize: 30,
      }),
    placeholderData: keepPreviousData,
    enabled: mode === "tonight",
  });

  function requestGeolocation() {
    if (typeof navigator === "undefined" || !navigator.geolocation) {
      setGeoStatus("Location unavailable on this browser.");
      return;
    }
    setGeoStatus("Getting location...");
    navigator.geolocation.getCurrentPosition(
      (pos) => {
        setUserLocation({
          lat: Number(pos.coords.latitude.toFixed(5)),
          lng: Number(pos.coords.longitude.toFixed(5)),
        });
        setSort("distance");
        setMode("tonight");
        setGeoStatus("Sorted by distance from you");
      },
      () => {
        setGeoStatus(`Location permission denied — pick a ${cityName} area chip instead.`);
      },
      { enableHighAccuracy: false, timeout: 8000 }
    );
  }

  const tonightItems = tonightQuery.data?.items ?? [];
  const mapPins = (() => {
    const grouped = new Map<
      string,
      {
        id: string;
        slug: string;
        name: string;
        areaName: string;
        latitude: number;
        longitude: number;
        lowestPriceKobo: number | null;
        count: number;
        available: boolean;
      }
    >();

    for (const s of tonightItems) {
      const existing = grouped.get(s.cinema.id);
      const isAvail =
        s.availabilityStatus === "Available" ||
        s.availabilityStatus === "Limited";
      if (!existing) {
        grouped.set(s.cinema.id, {
          id: s.cinema.id,
          slug: s.cinema.slug,
          name: s.cinema.name,
          areaName: s.cinema.area.name,
          latitude: s.cinema.latitude,
          longitude: s.cinema.longitude,
          lowestPriceKobo: isAvail ? s.priceKobo : null,
          count: 1,
          available: isAvail,
        });
      } else {
        existing.count += 1;
        existing.available = existing.available || isAvail;
        if (
          isAvail &&
          s.priceKobo !== null &&
          (existing.lowestPriceKobo === null ||
            s.priceKobo < existing.lowestPriceKobo)
        ) {
          existing.lowestPriceKobo = s.priceKobo;
        }
      }
    }

    return Array.from(grouped.values()).map((c) => ({
      id: c.id,
      slug: c.slug,
      name: c.name,
      areaName: c.areaName,
      latitude: c.latitude,
      longitude: c.longitude,
      label:
        c.lowestPriceKobo !== null
          ? formatNaira(c.lowestPriceKobo)
          : `${c.count} shows`,
      available: c.available,
      subtitle: `${c.count} matching showtime${c.count === 1 ? "" : "s"}`,
    }));
  })();

  const apiBase = getPublicApiBaseUrl();

  return (
    <div className="space-y-5">
      {/* Hero & Search */}
      <section className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs sm:p-6">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
              Find the cheapest available movie tickets in {cityName}
            </h1>
            <p className="mt-1 text-xs text-zinc-600 sm:text-sm">
              Compare live showtimes, Naira prices, availability, and {cityName} areas before you book.
            </p>
          </div>
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={requestGeolocation}
            className="self-start sm:self-auto shrink-0"
          >
            <Navigation className="h-3.5 w-3.5" />
            {userLocation ? "Location active" : "Near me"}
          </Button>
        </div>

        {geoStatus && (
          <p className="mt-2 text-xs text-zinc-600">{geoStatus}</p>
        )}

        {/* Mode Switch + Search */}
        <div className="mt-4 flex flex-col gap-3 sm:flex-row">
          <div className="relative flex-1">
            <Search className="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-zinc-400" />
            <Input
              type="search"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Search movie (e.g. Avengers: Doomsday, Five Figurines)..."
              aria-label="Search movies or cinemas"
              className="pl-10"
            />
          </div>

          <div className="grid grid-cols-2 rounded-xl border border-zinc-200 bg-zinc-100 p-1 sm:w-auto">
            <button
              type="button"
              onClick={() => setMode("movies")}
              className={`rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors ${
                mode === "movies"
                  ? "bg-white text-zinc-950 shadow-xs"
                  : "text-zinc-600 hover:text-zinc-900"
              }`}
            >
              By Movie
            </button>
            <button
              type="button"
              onClick={() => setMode("tonight")}
              className={`inline-flex items-center justify-center gap-1 rounded-lg px-3 py-1.5 text-xs font-semibold transition-colors ${
                mode === "tonight"
                  ? "bg-white text-zinc-950 shadow-xs"
                  : "text-zinc-600 hover:text-zinc-900"
              }`}
            >
              <Sparkles className="h-3 w-3" />
              Showtimes Near Me
            </button>
          </div>
        </div>

        {/* Lagos Corridor Filter Chips */}
        <div className="mt-3 flex gap-1.5 overflow-x-auto pb-1">
          <button
            type="button"
            onClick={() => setSelectedArea("")}
            className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium transition-colors ${
              selectedArea === ""
                ? "border-zinc-900 bg-zinc-900 text-white"
                : "border-zinc-200 bg-white text-zinc-700 hover:bg-zinc-50"
            }`}
          >
            All {cityName}
          </button>
          {areas.map((area) => (
            <button
              key={area.slug}
              type="button"
              onClick={() =>
                setSelectedArea(selectedArea === area.slug ? "" : area.slug)
              }
              className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium transition-colors ${
                selectedArea === area.slug
                  ? "border-zinc-900 bg-zinc-900 text-white"
                  : "border-zinc-200 bg-white text-zinc-700 hover:bg-zinc-50"
              }`}
            >
              {area.name}
            </button>
          ))}
        </div>

        {/* Screen Format / Experience Filter Chips */}
        <FormatFilterPills
          formats={formats}
          selectedFormat={selectedFormat}
          onSelect={setSelectedFormat}
          className="mt-2"
        />

        {/* Tonight Filter Bar */}
        {mode === "tonight" && (
          <div className="mt-3 flex flex-wrap items-center justify-between gap-2 border-t border-zinc-100 pt-3">
            <div className="flex flex-wrap items-center gap-1.5">
              {(
                [
                  { label: "Any budget", val: undefined },
                  { label: "≤ ₦6,000", val: 6000 },
                  { label: "≤ ₦8,000", val: 8000 },
                ] as const
              ).map((b) => (
                <button
                  key={b.label}
                  type="button"
                  onClick={() => setMaxPriceNgn(b.val)}
                  className={`rounded-lg border px-2.5 py-1 text-xs font-medium ${
                    maxPriceNgn === b.val
                      ? "border-emerald-700 bg-emerald-50 text-emerald-900"
                      : "border-zinc-200 bg-white text-zinc-700"
                  }`}
                >
                  {b.label}
                </button>
              ))}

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
                onChange={(e) => setSort(e.target.value as SortOption)}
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
        )}
      </section>

      {initialError && !moviesQuery.isSuccess && !tonightQuery.isSuccess && (
        <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900">
          {initialError}
        </div>
      )}

      {/* Content */}
      {mode === "movies" ? (
        <section aria-label={`Movies showing in ${cityName}`}>
          <div className="mb-3 flex items-center justify-between">
            <h2 className="text-sm font-semibold text-zinc-800">
              {moviesQuery.data
                ? `${moviesQuery.data.totalCount} movie${moviesQuery.data.totalCount === 1 ? "" : "s"} in ${cityName}`
                : `Movies in ${cityName}`}
            </h2>
            <Link
              href={withCityQuery("/cinemas", citySlug)}
              className="text-xs font-medium text-zinc-600 hover:text-zinc-950"
            >
              Browse all {metaQuery.data?.totalCinemas ?? 15} cinemas →
            </Link>
          </div>

          {moviesQuery.isLoading ? (
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
              {[1, 2, 3, 4, 5, 6].map((n) => (
                <div
                  key={n}
                  className="h-36 animate-pulse rounded-2xl border border-zinc-200 bg-white"
                />
              ))}
            </div>
          ) : moviesQuery.isError ? (
            <div className="rounded-2xl border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
              Could not load movies from the API. Check that the backend is running.
            </div>
          ) : (moviesQuery.data?.items.length ?? 0) === 0 ? (
            <div className="rounded-2xl border border-zinc-200 bg-white p-8 text-center">
              <p className="text-sm font-medium text-zinc-900">
                No matching movies found in this filter.
              </p>
              <p className="mt-1 text-xs text-zinc-500">
                Try clearing the area filter or searching another title.
              </p>
            </div>
          ) : (
            <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
              {moviesQuery.data?.items.map((movie) => (
                <Link
                  key={movie.id}
                  href={withCityQuery(`/movies/${movie.slug}`, citySlug)}
                  className="group flex gap-3.5 rounded-2xl border border-zinc-200 bg-white p-3.5 shadow-xs transition-all hover:border-zinc-400 hover:shadow-sm"
                >
                  <MoviePoster
                    src={movie.posterUrl}
                    title={movie.title}
                    className="h-28 w-20 shrink-0 rounded-xl"
                  />
                  <div className="flex min-w-0 flex-1 flex-col justify-between">
                    <div>
                      <h3 className="line-clamp-2 text-sm font-semibold text-zinc-950 group-hover:underline">
                        {movie.title}
                      </h3>
                      <div className="mt-1.5 flex flex-wrap gap-1">
                        {movie.formats.slice(0, 3).map((fmt) => (
                          <Badge key={fmt} variant="secondary" className="px-2 py-0 text-[11px]">
                            {fmt}
                          </Badge>
                        ))}
                        {movie.runtimeMinutes && (
                          <span className="text-[11px] text-zinc-500 self-center">
                            {movie.runtimeMinutes}m
                          </span>
                        )}
                      </div>
                    </div>

                    <div className="mt-2 pt-2 border-t border-zinc-100">
                      <div className="flex items-baseline justify-between gap-2">
                        <span className="text-sm font-bold text-emerald-800">
                          {movie.activeShowtimeCount === 0
                            ? "Upcoming · Notify me"
                            : movie.lowestPriceKobo !== null
                              ? `From ${formatNaira(movie.lowestPriceKobo)}`
                              : "Price on site"}
                        </span>
                        <span className="text-[11px] font-medium text-zinc-600">
                          {movie.activeShowtimeCount === 0
                            ? movie.releaseDate ?? "Soon"
                            : `${movie.availableCinemaCount} cinema${movie.availableCinemaCount === 1 ? "" : "s"}`}
                        </span>
                      </div>
                      {movie.earliestStartsAtUtc && (
                        <p className="mt-0.5 flex items-center gap-1 text-[11px] text-zinc-500">
                          <Clock className="h-3 w-3" />
                          Next: {formatUtcTimeLagos(movie.earliestStartsAtUtc)} WAT
                        </p>
                      )}
                    </div>
                  </div>
                </Link>
              ))}
            </div>
          )}
        </section>
      ) : (
        <section aria-label="Showtimes near you">
          <div className="mb-3 flex items-center justify-between">
            <h2 className="text-sm font-semibold text-zinc-800">
              {tonightQuery.data
                ? `${tonightQuery.data.totalCount} upcoming showtime${tonightQuery.data.totalCount === 1 ? "" : "s"}`
                : "Upcoming showtimes"}
            </h2>
          </div>

          {viewMode === "map" ? (
            <CinemaMap pins={mapPins} userLocation={userLocation} />
          ) : tonightQuery.isLoading ? (
            <div className="space-y-3">
              {[1, 2, 3, 4].map((n) => (
                <div
                  key={n}
                  className="h-24 animate-pulse rounded-2xl border border-zinc-200 bg-white"
                />
              ))}
            </div>
          ) : tonightItems.length === 0 ? (
            <div className="rounded-2xl border border-zinc-200 bg-white p-8 text-center">
              <p className="text-sm font-medium text-zinc-900">
                No showtimes match those filters.
              </p>
              <p className="mt-1 text-xs text-zinc-500">
                Note: Filtering by max budget hides listings whose cinema schedule does not publish prices upfront.
              </p>
            </div>
          ) : (
            <div className="space-y-2.5">
              {tonightItems.map((item) => (
                <article
                  key={item.id}
                  className="flex flex-col gap-3 rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs sm:flex-row sm:items-center sm:justify-between"
                >
                  <div className="min-w-0 space-y-1">
                    <div className="flex flex-wrap items-center gap-2">
                      {item.movie ? (
                        <Link
                          href={`/movies/${item.movie.slug}`}
                          className="text-sm font-bold text-zinc-950 hover:underline"
                        >
                          {item.movie.title}
                        </Link>
                      ) : null}
                      <Badge variant="secondary">
                        {formatExperienceLabel(item.format, item.seatTier)}
                      </Badge>
                      <AvailabilityBadge status={item.availabilityStatus} />
                    </div>

                    <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-zinc-600">
                      <Link
                        href={`/cinemas/${item.cinema.slug}`}
                        className="inline-flex items-center gap-1 font-medium text-zinc-800 hover:underline"
                      >
                        <MapPin className="h-3 w-3 text-zinc-400" />
                        {item.cinema.name} ({item.cinema.area.name})
                      </Link>
                      {item.distanceKm !== null && (
                        <span>{item.distanceKm} km away</span>
                      )}
                      <span className="font-semibold text-zinc-900">
                        {item.localDate} · {item.localTime} WAT
                      </span>
                    </div>

                    <FreshnessBadge freshness={item.freshness} />
                  </div>

                  <div className="flex items-center justify-between gap-3 border-t border-zinc-100 pt-2.5 sm:border-t-0 sm:pt-0 sm:justify-end">
                    <div className="text-left sm:text-right">
                      <div className="text-base font-bold text-zinc-950">
                        {formatNaira(item.priceKobo)}
                      </div>
                      <div className="text-[11px] text-zinc-500">
                        {formatPriceKindLabel(item.priceKind)}
                      </div>
                    </div>

                    <a
                      href={`${apiBase}${item.goPath}`}
                      target="_blank"
                      rel="noopener noreferrer"
                      className="inline-flex h-9 items-center gap-1.5 rounded-xl bg-zinc-900 px-3.5 text-xs font-semibold text-white hover:bg-zinc-800 shrink-0"
                    >
                      Book
                      <ExternalLink className="h-3.5 w-3.5" />
                    </a>
                  </div>
                </article>
              ))}
            </div>
          )}
        </section>
      )}
    </div>
  );
}
