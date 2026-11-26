import { HomeExplorer } from "@/components/home-explorer";
import { SiteShell } from "@/components/site-shell";
import { fetchCityMeta, fetchMovies } from "@/lib/api";

export const dynamic = "force-dynamic";

export default async function HomePage() {
  let meta = null;
  let movies = null;
  let error: string | null = null;

  try {
    [meta, movies] = await Promise.all([
      fetchCityMeta("lagos", true),
      fetchMovies({ city: "lagos", pageSize: 30 }, true),
    ]);
  } catch {
    error = "Live cinema feed is temporarily unreachable. Start the API or refresh shortly.";
  }

  return (
    <SiteShell activeNav="movies">
      <HomeExplorer
        initialMeta={meta}
        initialMovies={movies}
        initialError={error}
      />
    </SiteShell>
  );
}
