import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { HomeExplorer } from "@/components/home-explorer";
import type { CityMetaDto, MoviesListResponse } from "@/lib/types";

const mockMeta: CityMetaDto = {
  slug: "lagos",
  name: "Lagos",
  countryCode: "NG",
  currencyCode: "NGN",
  timezoneId: "Africa/Lagos",
  totalCinemas: 15,
  areas: [
    {
      slug: "vi-ikoyi",
      name: "Victoria Island & Ikoyi",
      centerLat: 6.4281,
      centerLng: 3.4219,
      cinemaCount: 4,
    },
    {
      slug: "lekki-ajah",
      name: "Lekki & Ajah",
      centerLat: 6.4474,
      centerLng: 3.5416,
      cinemaCount: 5,
    },
  ],
};

const mockMovies: MoviesListResponse = {
  city: "lagos",
  currencyCode: "NGN",
  timezoneId: "Africa/Lagos",
  page: 1,
  pageSize: 30,
  totalCount: 1,
  hasMore: false,
  items: [
    {
      id: "m1",
      slug: "five-figurines",
      title: "Five Figurines",
      posterUrl: null,
      runtimeMinutes: 120,
      rating: null,
      releaseDate: null,
      isFeatured: false,
      activeShowtimeCount: 10,
      availableCinemaCount: 4,
      lowestPriceKobo: 700000,
      earliestStartsAtUtc: "2026-11-26T13:00:00Z",
      formats: ["2D", "VIP"],
      lastVerifiedAt: "2026-11-26T12:00:00Z",
    },
  ],
};

describe("HomeExplorer", () => {
  it("renders Lagos areas and movies with Naira pricing", () => {
    const qc = new QueryClient();
    render(
      <QueryClientProvider client={qc}>
        <HomeExplorer initialMeta={mockMeta} initialMovies={mockMovies} />
      </QueryClientProvider>
    );

    expect(
      screen.getByText("Find the cheapest available movie tickets in Lagos")
    ).toBeInTheDocument();
    expect(screen.getByText("Victoria Island & Ikoyi")).toBeInTheDocument();
    expect(screen.getByText("Five Figurines")).toBeInTheDocument();
    expect(screen.getByText("From ₦7,000")).toBeInTheDocument();
  });
});
