import type {
  CinemaDetailResponse,
  CinemasListResponse,
  CityMetaDto,
  CitySummaryDto,
  MovieDetailResponse,
  MoviePriceHistoryResponse,
  MoviesListResponse,
  OutboundAnalyticsResponse,
  ShowtimeSearchResponse,
} from "./types";

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string
  ) {
    super(message);
    this.name = "ApiError";
  }
}

export function getPublicApiBaseUrl(): string {
  return (
    process.env.NEXT_PUBLIC_API_BASE_URL?.replace(/\/+$/, "") ||
    "http://localhost:5110"
  );
}

function getServerApiBaseUrl(): string {
  return (
    process.env.API_INTERNAL_BASE_URL?.replace(/\/+$/, "") ||
    getPublicApiBaseUrl()
  );
}

function buildQuery(
  params: Record<string, string | number | boolean | undefined | null>
): string {
  const sp = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== "") {
      sp.set(key, String(value));
    }
  }
  const qs = sp.toString();
  return qs ? `?${qs}` : "";
}

async function apiGet<T>(path: string, isServer = false): Promise<T> {
  const base = isServer ? getServerApiBaseUrl() : getPublicApiBaseUrl();
  const res = await fetch(`${base}${path}`, {
    ...(isServer ? { cache: "no-store" as const } : {}),
  });

  if (!res.ok) {
    const text = await res.text().catch(() => "");
    throw new ApiError(res.status, `API ${res.status} on ${path}: ${text}`);
  }

  return (await res.json()) as T;
}

export function fetchCities(
  isServer = false
): Promise<{ items: CitySummaryDto[] }> {
  return apiGet<{ items: CitySummaryDto[] }>("/api/v1/cities", isServer);
}

export function fetchCityMeta(
  city = "lagos",
  isServer = false
): Promise<CityMetaDto> {
  return apiGet<CityMetaDto>(
    `/api/v1/cities/${encodeURIComponent(city)}/meta`,
    isServer
  );
}

export function fetchMovies(
  params: {
    city?: string;
    q?: string;
    area?: string;
    date?: string;
    format?: string;
    featured?: boolean;
    page?: number;
    pageSize?: number;
  },
  isServer = false
): Promise<MoviesListResponse> {
  return apiGet<MoviesListResponse>(
    `/api/v1/movies${buildQuery({ city: params.city ?? "lagos", ...params })}`,
    isServer
  );
}

export function fetchMovieDetail(
  slug: string,
  params: {
    city?: string;
    date?: string;
    area?: string;
    lat?: number;
    lng?: number;
    format?: string;
    hideSoldOut?: boolean;
    sort?: string;
  } = {},
  isServer = false
): Promise<MovieDetailResponse> {
  return apiGet<MovieDetailResponse>(
    `/api/v1/movies/${encodeURIComponent(slug)}${buildQuery({ city: params.city ?? "lagos", ...params })}`,
    isServer
  );
}

export function fetchShowtimesSearch(
  params: {
    city?: string;
    movieSlug?: string;
    q?: string;
    area?: string;
    lat?: number;
    lng?: number;
    date?: string;
    maxPriceNgn?: number;
    format?: string;
    hideSoldOut?: boolean;
    sort?: string;
    page?: number;
    pageSize?: number;
  },
  isServer = false
): Promise<ShowtimeSearchResponse> {
  return apiGet<ShowtimeSearchResponse>(
    `/api/v1/showtimes/search${buildQuery({ city: params.city ?? "lagos", ...params })}`,
    isServer
  );
}

export function fetchCinemas(
  params: {
    city?: string;
    area?: string;
    format?: string;
    lat?: number;
    lng?: number;
  } = {},
  isServer = false
): Promise<CinemasListResponse> {
  return apiGet<CinemasListResponse>(
    `/api/v1/cinemas${buildQuery({ city: params.city ?? "lagos", ...params })}`,
    isServer
  );
}

export function fetchCinemaDetail(
  slug: string,
  params: { date?: string } = {},
  isServer = false
): Promise<CinemaDetailResponse> {
  return apiGet<CinemaDetailResponse>(
    `/api/v1/cinemas/${encodeURIComponent(slug)}${buildQuery(params)}`,
    isServer
  );
}

export function fetchMoviePriceHistory(
  slug: string,
  city?: string,
  isServer = false
): Promise<MoviePriceHistoryResponse> {
  return apiGet<MoviePriceHistoryResponse>(
    `/api/v1/movies/${encodeURIComponent(slug)}/price-history${buildQuery({ city })}`,
    isServer
  );
}

export function fetchOutboundAnalytics(
  params: { city?: string; days?: number } = {},
  isServer = false
): Promise<OutboundAnalyticsResponse> {
  return apiGet<OutboundAnalyticsResponse>(
    `/api/v1/analytics/outbound${buildQuery(params)}`,
    isServer
  );
}

export async function reportShowtimeIssue(
  showtimeId: string,
  payload: {
    reportType: "WrongPrice" | "SoldOut" | "WrongTime" | "BrokenLink";
    note?: string;
  }
): Promise<{ id: string; reportType: string }> {
  const res = await fetch(
    `${getPublicApiBaseUrl()}/api/v1/showtimes/${encodeURIComponent(showtimeId)}/report`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload),
    }
  );

  if (!res.ok) {
    const err = await res
      .json()
      .catch(() => ({ error: "Failed to submit report." }));
    throw new Error(err.error || `Failed (${res.status})`);
  }

  return res.json();
}

export function fetchVapidPublicKey(): Promise<{
  enabled: boolean;
  publicKey: string | null;
}> {
  return apiGet("/api/v1/alerts/vapid-public-key", false);
}

export async function createAlertSubscription(payload: {
  citySlug?: string;
  movieId?: string;
  movieSlug?: string;
  cinemaId?: string;
  areaSlug?: string;
  maxPriceNgn?: number;
  channel: "WebPush" | "Email" | "Both";
  email?: string;
  pushSubscription?: {
    endpoint: string;
    keys: { p256dh: string; auth: string };
  };
}): Promise<{
  id: string;
  movieSlug: string;
  movieTitle: string;
  channel: string;
  unsubscribeToken: string;
}> {
  const res = await fetch(`${getPublicApiBaseUrl()}/api/v1/alerts`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ citySlug: "lagos", ...payload }),
  });

  if (!res.ok) {
    const err = await res
      .json()
      .catch(() => ({ error: "Could not save alert." }));
    throw new Error(err.error || `Failed (${res.status})`);
  }

  return res.json();
}

export async function unsubscribeAlert(
  token: string
): Promise<{ unsubscribed: boolean }> {
  const res = await fetch(`${getPublicApiBaseUrl()}/api/v1/alerts/unsubscribe`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ token }),
  });

  if (!res.ok) {
    const err = await res
      .json()
      .catch(() => ({ error: "Unsubscribe failed." }));
    throw new Error(err.error || `Failed (${res.status})`);
  }

  return res.json();
}
