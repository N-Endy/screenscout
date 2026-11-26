"use client";

import dynamic from "next/dynamic";
import type { MapMarkerPin } from "./cinema-map-inner";

const CinemaMapInner = dynamic(() => import("./cinema-map-inner"), {
  ssr: false,
  loading: () => (
    <div className="flex h-[360px] w-full items-center justify-center rounded-2xl border border-zinc-200 bg-zinc-100 text-sm text-zinc-500">
      Loading Lagos map...
    </div>
  ),
});

export function CinemaMap(props: {
  pins: MapMarkerPin[];
  userLocation?: { lat: number; lng: number } | null;
  heightClass?: string;
}) {
  return <CinemaMapInner {...props} />;
}
