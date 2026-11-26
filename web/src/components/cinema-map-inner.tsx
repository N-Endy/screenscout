"use client";

import { useEffect, useRef } from "react";
import L from "leaflet";
import "leaflet/dist/leaflet.css";

export interface MapMarkerPin {
  id: string;
  slug: string;
  name: string;
  areaName: string;
  latitude: number;
  longitude: number;
  label: string;
  available: boolean;
  subtitle?: string;
}

export default function CinemaMapInner({
  pins,
  userLocation,
  heightClass = "h-[360px]",
}: {
  pins: MapMarkerPin[];
  userLocation?: { lat: number; lng: number } | null;
  heightClass?: string;
}) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const mapRef = useRef<L.Map | null>(null);

  useEffect(() => {
    if (!containerRef.current) return;

    if (!mapRef.current) {
      mapRef.current = L.map(containerRef.current, {
        center: [6.4698, 3.41],
        zoom: 11,
        scrollWheelZoom: false,
      });

      L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
        attribution: "&copy; OpenStreetMap contributors",
        maxZoom: 19,
      }).addTo(mapRef.current);
    }

    const map = mapRef.current;
    const layerGroup = L.layerGroup().addTo(map);
    const bounds: [number, number][] = [];

    for (const pin of pins) {
      if (!Number.isFinite(pin.latitude) || !Number.isFinite(pin.longitude)) {
        continue;
      }
      bounds.push([pin.latitude, pin.longitude]);

      const pillClass = pin.available
        ? "background:#065f46;color:#fff;border:2px solid #fff;"
        : "background:#52525b;color:#fff;border:2px solid #fff;";

      const icon = L.divIcon({
        className: "doomsday-map-pin",
        html: `<div style="${pillClass}padding:3px 8px;border-radius:999px;font-size:11px;font-weight:600;white-space:nowrap;box-shadow:0 2px 6px rgba(0,0,0,0.28);transform:translate(-50%,-50%);display:inline-block;">${escapeHtml(pin.label)}</div>`,
        iconSize: [0, 0],
      });

      const marker = L.marker([pin.latitude, pin.longitude], { icon }).addTo(layerGroup);
      marker.bindPopup(
        `<div style="min-width:170px;font-family:system-ui,sans-serif;">
          <div style="font-weight:700;font-size:13px;margin-bottom:2px;">${escapeHtml(pin.name)}</div>
          <div style="font-size:11px;color:#52525b;margin-bottom:6px;">${escapeHtml(pin.areaName)}${pin.subtitle ? " · " + escapeHtml(pin.subtitle) : ""}</div>
          <a href="/cinemas/${encodeURIComponent(pin.slug)}" style="display:inline-block;background:#18181b;color:#fff;padding:4px 10px;border-radius:8px;font-size:11px;text-decoration:none;font-weight:600;">View schedule →</a>
        </div>`
      );
    }

    if (userLocation) {
      bounds.push([userLocation.lat, userLocation.lng]);
      const userIcon = L.divIcon({
        className: "doomsday-user-pin",
        html: `<div style="width:14px;height:14px;border-radius:999px;background:#2563eb;border:3px solid #fff;box-shadow:0 0 0 3px rgba(37,99,235,0.25);transform:translate(-50%,-50%);"></div>`,
        iconSize: [0, 0],
      });
      L.marker([userLocation.lat, userLocation.lng], { icon: userIcon })
        .addTo(layerGroup)
        .bindPopup("Your location");
    }

    if (bounds.length === 1) {
      map.setView(bounds[0], 14);
    } else if (bounds.length > 1) {
      map.fitBounds(bounds, { padding: [32, 32], maxZoom: 13 });
    }

    return () => {
      layerGroup.remove();
    };
  }, [pins, userLocation]);

  useEffect(() => {
    return () => {
      mapRef.current?.remove();
      mapRef.current = null;
    };
  }, []);

  return (
    <div
      ref={containerRef}
      className={`w-full rounded-2xl border border-zinc-200 overflow-hidden z-0 ${heightClass}`}
      aria-label="Lagos cinemas map"
    />
  );
}

function escapeHtml(text: string): string {
  return text
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}
