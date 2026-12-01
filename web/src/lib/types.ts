export type StalenessLevel = "fresh" | "aging" | "stale_warning" | "expired";

export interface AreaDto {
  slug: string;
  name: string;
  centerLat: number;
  centerLng: number;
  cinemaCount: number;
}

export interface CityMetaDto {
  slug: string;
  name: string;
  countryCode: string;
  currencyCode: string;
  timezoneId: string;
  areas: AreaDto[];
  totalCinemas: number;
  formats?: string[];
}

export interface FreshnessDto {
  lastVerifiedAt: string;
  ageMinutes: number;
  stalenessLevel: StalenessLevel;
  sourceKey: string;
  sourceUrl: string;
}

export interface MovieListItemDto {
  id: string;
  slug: string;
  title: string;
  posterUrl: string | null;
  runtimeMinutes: number | null;
  rating: string | null;
  releaseDate: string | null;
  isFeatured: boolean;
  activeShowtimeCount: number;
  availableCinemaCount: number;
  lowestPriceKobo: number | null;
  earliestStartsAtUtc: string | null;
  formats: string[];
  lastVerifiedAt: string | null;
}

export interface MoviesListResponse {
  city: string;
  currencyCode: string;
  timezoneId: string;
  items: MovieListItemDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  hasMore: boolean;
}

export interface CinemaSummaryRef {
  id: string;
  slug: string;
  name: string;
  chainName: string;
  address: string;
  latitude: number;
  longitude: number;
  promoNotes?: string | null;
  area: {
    slug: string;
    name: string;
  };
}

export interface ShowtimeItemDto {
  id: string;
  startsAtUtc: string;
  localTime: string;
  localDate: string;
  format: string;
  seatTier: string | null;
  priceKobo: number | null;
  priceKind: string;
  availabilityStatus: string;
  goPath: string;
  bookingUrl: string;
  distanceKm: number | null;
  freshness: FreshnessDto;
  cinema: CinemaSummaryRef;
  movie?: {
    id: string;
    slug: string;
    title: string;
    posterUrl: string | null;
    runtimeMinutes: number | null;
  };
}

export interface ShowtimeTierSummaryDto {
  format: string;
  seatTier: string | null;
  showtimeCount: number;
  availableCount: number;
  lowestPriceKobo: number | null;
  highestPriceKobo: number | null;
}

export interface CinemaPriceTierDto {
  format: string;
  seatTier: string | null;
  label: string;
  priceKobo: number;
  priceKind: string;
  conditionNote: string | null;
  sourceUrl: string;
  lastVerifiedAt: string;
}

export interface MovieDetailCinemaSummary {
  id: string;
  slug: string;
  name: string;
  chainName: string;
  address: string;
  latitude: number;
  longitude: number;
  area: { slug: string; name: string };
  distanceKm: number | null;
  lowestPriceKobo: number | null;
  showtimeCount: number;
  hasAvailable: boolean;
  priceTiers?: CinemaPriceTierDto[];
}

export interface MovieDetailResponse {
  city: {
    slug: string;
    name: string;
    currencyCode: string;
    timezoneId: string;
  };
  movie: {
    id: string;
    slug: string;
    title: string;
    posterUrl: string | null;
    runtimeMinutes: number | null;
    rating: string | null;
    releaseDate: string | null;
    isFeatured: boolean;
  };
  availableDates: string[];
  tierBreakdown?: ShowtimeTierSummaryDto[];
  showtimes: ShowtimeItemDto[];
  cinemasSummary: MovieDetailCinemaSummary[];
}

export interface ShowtimeSearchResponse {
  city: string;
  currencyCode: string;
  timezoneId: string;
  items: ShowtimeItemDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  hasMore: boolean;
}

export interface CinemaListItemDto {
  id: string;
  slug: string;
  name: string;
  chainName: string;
  address: string;
  latitude: number;
  longitude: number;
  distanceKm: number | null;
  bookingBaseUrl: string;
  promoNotes: string | null;
  lastScrapedAt: string | null;
  lastScrapeStatus: string | null;
  activeShowtimeCount: number;
  lowestPriceKobo: number | null;
  formats?: string[];
  priceTiers?: CinemaPriceTierDto[];
  area: { slug: string; name: string };
}

export interface CinemasListResponse {
  city: string;
  currencyCode: string;
  items: CinemaListItemDto[];
}

export interface CinemaDetailResponse {
  cinema: {
    id: string;
    slug: string;
    name: string;
    chainName: string;
    address: string;
    latitude: number;
    longitude: number;
    bookingBaseUrl: string;
    promoNotes: string | null;
    lastScrapedAt: string | null;
    lastScrapeStatus: string | null;
    city: {
      slug: string;
      name: string;
      currencyCode: string;
      timezoneId: string;
    };
    area: { slug: string; name: string };
  };
  availableDates: string[];
  priceTiers?: CinemaPriceTierDto[];
  tierBreakdown?: ShowtimeTierSummaryDto[];
  showtimes: Array<{
    id: string;
    startsAtUtc: string;
    localTime: string;
    localDate: string;
    format: string;
    seatTier: string | null;
    priceKobo: number | null;
    priceKind: string;
    availabilityStatus: string;
    goPath: string;
    bookingUrl: string;
    freshness: FreshnessDto;
    movie: {
      id: string;
      slug: string;
      title: string;
      posterUrl: string | null;
      runtimeMinutes: number | null;
    };
  }>;
}

export interface CitySummaryDto {
  slug: string;
  name: string;
  countryCode: string;
  currencyCode: string;
  timezoneId: string;
  cinemaCount: number;
}

export interface MoviePriceHistoryResponse {
  movieSlug: string;
  movieTitle: string;
  city: string | null;
  summary: {
    snapshotCount: number;
    minPriceKobo: number | null;
    maxPriceKobo: number | null;
    latestCapturedAt: string | null;
  };
  snapshots: Array<{
    showtimeId: string;
    cinemaName: string;
    cinemaSlug: string;
    citySlug: string;
    format: string;
    seatTier: string | null;
    startsAtUtc: string;
    priceKobo: number | null;
    priceKind: string;
    availabilityStatus: string;
    capturedAt: string;
  }>;
}

export interface OutboundAnalyticsResponse {
  days: number;
  city: string | null;
  totalClicks: number;
  byChain: Array<{ chainName: string; clicks: number }>;
  byCity: Array<{ citySlug: string; cityName: string; clicks: number }>;
  byFormat: Array<{ format: string; clicks: number }>;
  topCinemas: Array<{
    cinemaSlug: string;
    cinemaName: string;
    chainName: string;
    cityName: string;
    clicks: number;
  }>;
  daily: Array<{ date: string; clicks: number }>;
}
