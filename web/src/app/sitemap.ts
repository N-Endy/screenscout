import type { MetadataRoute } from "next";
import { fetchCinemas, fetchMovies } from "@/lib/api";

export const dynamic = "force-dynamic";

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const baseUrl = (
    process.env.NEXT_PUBLIC_SITE_URL || "http://localhost:3000"
  ).replace(/\/+$/, "");

  const entries: MetadataRoute.Sitemap = [
    { url: `${baseUrl}/`, changeFrequency: "hourly", priority: 1.0 },
    { url: `${baseUrl}/cinemas`, changeFrequency: "daily", priority: 0.8 },
    { url: `${baseUrl}/data-sources`, changeFrequency: "monthly", priority: 0.4 },
    { url: `${baseUrl}/privacy`, changeFrequency: "monthly", priority: 0.3 },
    { url: `${baseUrl}/terms`, changeFrequency: "monthly", priority: 0.3 },
  ];

  try {
    const [movies, cinemas] = await Promise.all([
      fetchMovies({ city: "lagos", pageSize: 50 }, true),
      fetchCinemas({ city: "lagos" }, true),
    ]);

    for (const m of movies.items) {
      entries.push({
        url: `${baseUrl}/movies/${m.slug}`,
        changeFrequency: "hourly",
        priority: 0.9,
      });
    }

    for (const c of cinemas.items) {
      entries.push({
        url: `${baseUrl}/cinemas/${c.slug}`,
        changeFrequency: "daily",
        priority: 0.7,
      });
    }
  } catch {
    // Return static entries if API is temporarily unreachable
  }

  return entries;
}
