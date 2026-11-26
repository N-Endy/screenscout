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
