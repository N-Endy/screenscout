import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { MovieShowtimesClient } from "@/components/movie-showtimes-client";
import { SiteShell } from "@/components/site-shell";
import { ApiError, fetchCityMeta, fetchMovieDetail } from "@/lib/api";

export const dynamic = "force-dynamic";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ slug: string }>;
}): Promise<Metadata> {
  const { slug } = await params;
  try {
    const detail = await fetchMovieDetail(slug, { city: "lagos" }, true);
    return {
      title: `${detail.movie.title} Showtimes & Prices in Lagos | ScreenScout`,
      description: `Compare live ${detail.movie.title} ticket prices, formats, and availability across Lagos cinemas.`,
    };
  } catch {
    return {
      title: "Movie Showtimes in Lagos | ScreenScout",
    };
  }
}

export default async function MovieDetailPage({
  params,
}: {
  params: Promise<{ slug: string }>;
}) {
  const { slug } = await params;

  let detail = null;
  let cityMeta = null;

  try {
    [detail, cityMeta] = await Promise.all([
      fetchMovieDetail(slug, { city: "lagos" }, true),
      fetchCityMeta("lagos", true).catch(() => null),
    ]);
  } catch (err) {
    if (err instanceof ApiError && err.status === 404) {
      notFound();
    }
  }

  return (
    <SiteShell activeNav="movies">
      <MovieShowtimesClient
        slug={slug}
        initialDetail={detail}
        cityMeta={cityMeta}
      />
    </SiteShell>
  );
}
