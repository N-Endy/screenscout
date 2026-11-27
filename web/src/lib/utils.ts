import { clsx, type ClassValue } from "clsx";
import { twMerge } from "tailwind-merge";
import type { FreshnessDto, ShowtimeItemDto } from "./types";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export function formatNaira(kobo: number | null | undefined): string {
  if (kobo === null || kobo === undefined) {
    return "Price on cinema site";
  }
  const naira = Math.round(kobo / 100);
  return `₦${naira.toLocaleString("en-NG")}`;
}

export function formatPriceKindLabel(priceKind: string): string {
  switch (priceKind) {
    case "BaseTicket":
      return "Base ticket";
    case "IncludesBundle":
      return "Includes bundle";
    case "IncludesFee":
      return "Includes fee";
    case "EstimatedRange":
      return "From (cinema tier)";
    default:
      return "Check cinema site";
  }
}

export function formatFreshnessLabel(freshness: FreshnessDto): string {
  const mins = freshness.ageMinutes;
  const ageText =
    mins < 1
      ? "just now"
      : mins < 60
        ? `${mins}m ago`
        : `${Math.floor(mins / 60)}h ago`;

  if (freshness.stalenessLevel === "expired") {
    return `Stale (${ageText}) · confirm on cinema site`;
  }
  if (freshness.stalenessLevel === "stale_warning") {
    return `May be outdated · ${ageText}`;
  }
  return `Checked ${ageText}`;
}

export function formatLocalDateChip(dateStr: string): string {
  const [y, m, d] = dateStr.split("-").map(Number);
  if (!y || !m || !d) return dateStr;
  const dt = new Date(Date.UTC(y, m - 1, d));
  return dt.toLocaleDateString("en-NG", {
    weekday: "short",
    month: "short",
    day: "numeric",
    timeZone: "UTC",
  });
}

export function formatUtcTimeLagos(isoUtc: string | null): string {
  if (!isoUtc) return "";
  const dt = new Date(isoUtc);
  return dt.toLocaleTimeString("en-NG", {
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
    timeZone: "Africa/Lagos",
  });
}

export function formatExperienceLabel(
  format: string,
  seatTier?: string | null
): string {
  const fmt = format.trim();
  const tier = seatTier?.trim() ?? "";
  if (!tier || tier.toLowerCase() === fmt.toLowerCase()) {
    return fmt;
  }
  if (fmt.toUpperCase() === "VIP" && tier.toUpperCase() === "VVIP") {
    return "VVIP";
  }
  return `${fmt} · ${tier}`;
}

export function buildWhatsAppShareText(
  movieTitle: string,
  showtimes: ShowtimeItemDto[],
  pageUrl?: string
): string {
  const top = showtimes.slice(0, 3);
  if (top.length === 0) {
    return `Checking showtimes for ${movieTitle} in Lagos on ScreenScout${pageUrl ? `: ${pageUrl}` : ""}`;
  }

  const lines = top.map((s) => {
    const price = formatNaira(s.priceKobo);
    const tier = formatExperienceLabel(s.format, s.seatTier);
    const dist = s.distanceKm !== null ? ` · ${s.distanceKm}km` : "";
    return `• ${s.cinema.name} (${s.cinema.area.name}${dist}) — ${s.localDate} ${s.localTime} WAT · ${tier} · ${price}`;
  });

  const footer = pageUrl ? `\nCompare all options: ${pageUrl}` : "";
  return `🎬 *${movieTitle}* in Lagos:\n${lines.join("\n")}${footer}`;
}
