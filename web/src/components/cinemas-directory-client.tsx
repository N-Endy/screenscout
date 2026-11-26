"use client";

import { useState } from "react";
import Link from "next/link";
import { useQuery } from "@tanstack/react-query";
import { List, Map as MapIcon, MapPin, Navigation, Tag } from "lucide-react";
import { CinemaMap } from "@/components/cinema-map";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { fetchCinemas, fetchCityMeta } from "@/lib/api";
import type { CinemasListResponse, CityMetaDto } from "@/lib/types";
import { formatNaira } from "@/lib/utils";

export function CinemasDirectoryClient({
  initialMeta,
  initialCinemas,
}: {
  initialMeta: CityMetaDto | null;
  initialCinemas: CinemasListResponse | null;
}) {
  const [selectedArea, setSelectedArea] = useState("");
  const [viewMode, setViewMode] = useState<"list" | "map">("list");
  const [userLocation, setUserLocation] = useState<{
    lat: number;
    lng: number;
  } | null>(null);

  const metaQuery = useQuery({
    queryKey: ["city-meta", "lagos"],
    queryFn: () => fetchCityMeta("lagos"),
    initialData: initialMeta ?? undefined,
    staleTime: 15 * 60 * 1000,
  });

  const query = useQuery({
    queryKey: [
      "cinemas",
      "lagos",
      selectedArea,
      userLocation?.lat,
      userLocation?.lng,
    ],
    queryFn: () =>
      fetchCinemas({
        city: "lagos",
        area: selectedArea || undefined,
        lat: userLocation?.lat,
        lng: userLocation?.lng,
      }),
    initialData:
      !selectedArea && !userLocation && initialCinemas
        ? initialCinemas
        : undefined,
  });

  function requestGeo() {
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition((pos) => {
      setUserLocation({
        lat: Number(pos.coords.latitude.toFixed(5)),
        lng: Number(pos.coords.longitude.toFixed(5)),
      });
    });
  }

  const items = query.data?.items ?? [];
  const pins = items.map((c) => ({
    id: c.id,
    slug: c.slug,
    name: c.name,
    areaName: c.area.name,
    latitude: c.latitude,
    longitude: c.longitude,
    label:
      c.lowestPriceKobo !== null
        ? formatNaira(c.lowestPriceKobo)
        : c.chainName,
    available: c.activeShowtimeCount > 0,
    subtitle:
      c.activeShowtimeCount > 0
        ? `${c.activeShowtimeCount} upcoming shows`
        : "Schedule pending",
  }));

  return (
    <div className="space-y-5">
      <section className="rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs sm:p-6">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
              Lagos Cinemas
            </h1>
            <p className="mt-1 text-xs text-zinc-600 sm:text-sm">
              {items.length} cinemas across Victoria Island, Lekki, Ikeja, Yaba/Surulere, and Festac.
            </p>
          </div>
          <div className="flex items-center gap-2">
            <Button variant="outline" size="sm" onClick={requestGeo}>
              <Navigation className="h-3.5 w-3.5" />
              {userLocation ? "Sorted nearest" : "Sort nearest"}
            </Button>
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
                <List className="h-4 w-4" />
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
                <MapIcon className="h-4 w-4" />
              </button>
            </div>
          </div>
        </div>

        <div className="mt-3 flex gap-1.5 overflow-x-auto pb-1">
          <button
            type="button"
            onClick={() => setSelectedArea("")}
            className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium ${
              selectedArea === ""
                ? "border-zinc-900 bg-zinc-900 text-white"
                : "border-zinc-200 bg-white text-zinc-700"
            }`}
          >
            All areas
          </button>
          {(metaQuery.data?.areas ?? []).map((area) => (
            <button
              key={area.slug}
              type="button"
              onClick={() =>
                setSelectedArea(selectedArea === area.slug ? "" : area.slug)
              }
              className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium ${
                selectedArea === area.slug
                  ? "border-zinc-900 bg-zinc-900 text-white"
                  : "border-zinc-200 bg-white text-zinc-700"
              }`}
            >
              {area.name}
            </button>
          ))}
        </div>
      </section>

      {viewMode === "map" ? (
        <CinemaMap pins={pins} userLocation={userLocation} heightClass="h-[440px]" />
      ) : (
        <div className="grid gap-3 sm:grid-cols-2">
          {items.map((cinema) => (
            <Link
              key={cinema.id}
              href={`/cinemas/${cinema.slug}`}
              className="flex flex-col justify-between rounded-2xl border border-zinc-200 bg-white p-4 shadow-xs transition-all hover:border-zinc-400 hover:shadow-sm"
            >
              <div>
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <h2 className="text-base font-semibold text-zinc-950">
                      {cinema.name}
                    </h2>
                    <p className="mt-0.5 flex items-center gap-1 text-xs text-zinc-500">
                      <MapPin className="h-3 w-3 shrink-0" />
                      {cinema.area.name}
                      {cinema.distanceKm !== null
                        ? ` · ${cinema.distanceKm} km`
                        : ""}
                    </p>
                  </div>
                  <Badge
                    variant={
                      cinema.activeShowtimeCount > 0 ? "success" : "secondary"
                    }
                  >
                    {cinema.activeShowtimeCount > 0
                      ? `${cinema.activeShowtimeCount} shows`
                      : "Pending"}
                  </Badge>
                </div>

                <p className="mt-2 text-xs text-zinc-600">{cinema.address}</p>

                {cinema.promoNotes && (
                  <p className="mt-2 flex items-start gap-1.5 rounded-xl bg-zinc-50 p-2.5 text-xs text-zinc-700">
                    <Tag className="h-3.5 w-3.5 shrink-0 text-emerald-700 mt-0.5" />
                    <span>{cinema.promoNotes}</span>
                  </p>
                )}
              </div>

              <div className="mt-3 flex items-center justify-between border-t border-zinc-100 pt-2.5 text-xs">
                <span className="font-semibold text-zinc-900">
                  {cinema.lowestPriceKobo !== null
                    ? `From ${formatNaira(cinema.lowestPriceKobo)}`
                    : "View schedule"}
                </span>
                <span className="font-medium text-zinc-600">Details →</span>
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  );
}
