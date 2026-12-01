"use client";

import { MapPin } from "lucide-react";
import { SUPPORTED_CITIES } from "@/lib/cities";

export function CitySwitcher({
  citySlug = "lagos",
}: {
  citySlug?: string;
}) {
  function handleChange(nextCity: string) {
    if (typeof window === "undefined") return;
    const { pathname } = window.location;
    const targetPath = pathname.startsWith("/cinemas/")
      ? "/cinemas"
      : pathname === "/analytics" || pathname === "/" || pathname === "/cinemas" || pathname.startsWith("/movies/")
        ? pathname
        : "/";

    const url = new URL(targetPath, window.location.origin);
    if (nextCity !== "lagos") {
      url.searchParams.set("city", nextCity);
    }
    window.location.assign(`${url.pathname}${url.search}`);
  }

  return (
    <label className="inline-flex max-w-[116px] items-center gap-1 rounded-full border border-zinc-200 bg-white px-2 py-1 text-[11px] font-medium text-zinc-800 shadow-2xs sm:max-w-none sm:px-2.5 sm:text-xs">
      <MapPin className="h-3 w-3 shrink-0 text-zinc-500" aria-hidden="true" />
      <select
        aria-label="Select city"
        value={citySlug}
        onChange={(e) => handleChange(e.target.value)}
        className="w-full cursor-pointer truncate bg-transparent pr-0.5 text-[11px] font-medium text-zinc-900 focus:outline-none sm:w-auto sm:pr-1 sm:text-xs"
      >
        {SUPPORTED_CITIES.map((c) => (
          <option key={c.slug} value={c.slug}>
            {c.name} · ₦
          </option>
        ))}
      </select>
    </label>
  );
}
