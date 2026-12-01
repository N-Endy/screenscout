import type { MetadataRoute } from "next";
import { fetchCinemas, fetchMovies } from "@/lib/api";
import { SUPPORTED_CITIES, withCityQuery } from "@/lib/cities";

export const dynamic = "force-dynamic";

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const baseUrl = (
    process.env.NEXT_PUBLIC_SITE_URL || "http://localhost:3000"
  ).replace(/\/+$/, "");

  const entries: MetadataRoute.Sitemap = [
    { url: `${baseUrl}/`, changeFrequency: "hourly", priority: 1.0 },
    { url: `${baseUrl}/cinemas`, changeFrequency: "daily", priority: 0.8 },
    { url: `${baseUrl}/analytics`, changeFrequency: "daily", priority: 0.5 },
    { url: `${baseUrl}/data-sources`, changeFrequency: "monthly", priority: 0.4 },
    { url: `${baseUrl}/privacy`, changeFrequency: "monthly", priority: 0.3 },
    { url: `${baseUrl}/terms`, changeFrequency: "monthly", priority: 0.3 },
  ];

  const seenMovies = new Set<string>();
  const seenCinemas = new Set<string>();

  for (const city of SUPPORTED_CITIES) {
    if (city.slug !== "lagos") {
      entries.push({
        url: `${baseUrl}${withCityQuery("/", city.slug)}`,
        changeFrequency: "hourly",
        priority: 0.85,
      });
      entries.push({
        url: `${baseUrl}${withCityQuery("/cinemas", city.slug)}`,
        changeFrequency: "daily",
        priority: 0.75,
      });
    }

    try {
      const [movies, cinemas] = await Promise.all([
        fetchMovies({ city: city.slug, pageSize: 50 }, true),
        fetchCinemas({ city: city.slug }, true),
      ]);

      for (const m of movies.items) {
        if (!seenMovies.has(m.slug)) {
          seenMovies.add(m.slug);
          entries.push({
            url: `${baseUrl}${withCityQuery(`/movies/${m.slug}`, city.slug)}`,
            changeFrequency: "hourly",
            priority: 0.9,
          });
        }
      }

      for (const c of cinemas.items) {
        if (!seenCinemas.has(c.slug)) {
          seenCinemas.add(c.slug);
          entries.push({
            url: `${baseUrl}/cinemas/${c.slug}`,
            changeFrequency: "daily",
            priority: 0.7,
          });
        }
      }
    } catch {
      // Continue remaining cities if one call fails
    }
  }

  return entries;
}
