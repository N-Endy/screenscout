import { HomeExplorer } from "@/components/home-explorer";
import { SiteShell } from "@/components/site-shell";
import { fetchCityMeta, fetchMovies } from "@/lib/api";
import { normalizeCitySlug } from "@/lib/cities";

export const dynamic = "force-dynamic";

export default async function HomePage({
  searchParams,
}: {
  searchParams: Promise<{ city?: string | string[] }>;
}) {
  const sp = await searchParams;
  const citySlug = normalizeCitySlug(sp.city);

  let meta = null;
  let movies = null;
  let error: string | null = null;

  try {
    [meta, movies] = await Promise.all([
      fetchCityMeta(citySlug, true),
      fetchMovies({ city: citySlug, pageSize: 30 }, true),
    ]);
  } catch {
    error = "Live cinema feed is temporarily unreachable. Start the API or refresh shortly.";
  }

  return (
    <SiteShell activeNav="movies" citySlug={citySlug}>
      <HomeExplorer
        citySlug={citySlug}
        initialMeta={meta}
        initialMovies={movies}
        initialError={error}
      />
    </SiteShell>
  );
}
