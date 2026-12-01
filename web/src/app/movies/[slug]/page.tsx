import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { MovieShowtimesClient } from "@/components/movie-showtimes-client";
import { SiteShell } from "@/components/site-shell";
import { ApiError, fetchCityMeta, fetchMovieDetail } from "@/lib/api";
import { getCityDisplayName, normalizeCitySlug } from "@/lib/cities";

export const dynamic = "force-dynamic";

export async function generateMetadata({
  params,
  searchParams,
}: {
  params: Promise<{ slug: string }>;
  searchParams: Promise<{ city?: string | string[] }>;
}): Promise<Metadata> {
  const [{ slug }, sp] = await Promise.all([params, searchParams]);
  const citySlug = normalizeCitySlug(sp.city);
  const cityName = getCityDisplayName(citySlug);
  try {
    const detail = await fetchMovieDetail(slug, { city: citySlug }, true);
    return {
      title: `${detail.movie.title} Showtimes & Prices in ${cityName} | ScreenScout`,
      description: `Compare live ${detail.movie.title} ticket prices, formats, and availability across ${cityName} cinemas.`,
    };
  } catch {
    return {
      title: `Movie Showtimes in ${cityName} | ScreenScout`,
    };
  }
}

export default async function MovieDetailPage({
  params,
  searchParams,
}: {
  params: Promise<{ slug: string }>;
  searchParams: Promise<{ city?: string | string[] }>;
}) {
  const [{ slug }, sp] = await Promise.all([params, searchParams]);
  const citySlug = normalizeCitySlug(sp.city);

  let detail = null;
  let cityMeta = null;

  try {
    [detail, cityMeta] = await Promise.all([
      fetchMovieDetail(slug, { city: citySlug }, true),
      fetchCityMeta(citySlug, true).catch(() => null),
    ]);
  } catch (err) {
    if (err instanceof ApiError && err.status === 404) {
      notFound();
    }
  }

  return (
    <SiteShell activeNav="movies" citySlug={citySlug}>
      <MovieShowtimesClient
        slug={slug}
        citySlug={citySlug}
        initialDetail={detail}
        cityMeta={cityMeta}
      />
    </SiteShell>
  );
}
