export interface SupportedCity {
  slug: string;
  name: string;
  currencyCode: string;
}

export const SUPPORTED_CITIES: SupportedCity[] = [
  { slug: "lagos", name: "Lagos", currencyCode: "NGN" },
  { slug: "abuja", name: "Abuja", currencyCode: "NGN" },
  { slug: "port-harcourt", name: "Port Harcourt", currencyCode: "NGN" },
  { slug: "ibadan", name: "Ibadan", currencyCode: "NGN" },
];

export function normalizeCitySlug(raw?: string | string[] | null): string {
  const candidate = Array.isArray(raw) ? raw[0] : raw;
  const normalized = candidate?.trim().toLowerCase();
  if (normalized && SUPPORTED_CITIES.some((c) => c.slug === normalized)) {
    return normalized;
  }
  return "lagos";
}

export function getCityDisplayName(slug?: string | null): string {
  const match = SUPPORTED_CITIES.find(
    (c) => c.slug === (slug ?? "lagos").trim().toLowerCase()
  );
  return match?.name ?? "Lagos";
}

export function withCityQuery(path: string, citySlug: string): string {
  if (!citySlug || citySlug === "lagos") {
    return path;
  }
  const sep = path.includes("?") ? "&" : "?";
  return `${path}${sep}city=${encodeURIComponent(citySlug)}`;
}
