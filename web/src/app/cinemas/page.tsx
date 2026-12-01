import { CinemasDirectoryClient } from "@/components/cinemas-directory-client";
import { SiteShell } from "@/components/site-shell";
import { fetchCinemas, fetchCityMeta } from "@/lib/api";
import { normalizeCitySlug } from "@/lib/cities";

export const dynamic = "force-dynamic";

export default async function CinemasPage({
  searchParams,
}: {
  searchParams: Promise<{ city?: string | string[] }>;
}) {
  const sp = await searchParams;
  const citySlug = normalizeCitySlug(sp.city);

  let meta = null;
  let cinemas = null;

  try {
    [meta, cinemas] = await Promise.all([
      fetchCityMeta(citySlug, true),
      fetchCinemas({ city: citySlug }, true),
    ]);
  } catch {
    // Client query handles retry gracefully
  }

  return (
    <SiteShell activeNav="cinemas" citySlug={citySlug}>
      <CinemasDirectoryClient
        citySlug={citySlug}
        initialMeta={meta}
        initialCinemas={cinemas}
      />
    </SiteShell>
  );
}
