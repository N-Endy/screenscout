import { CinemasDirectoryClient } from "@/components/cinemas-directory-client";
import { SiteShell } from "@/components/site-shell";
import { fetchCinemas, fetchCityMeta } from "@/lib/api";

export const dynamic = "force-dynamic";

export default async function CinemasPage() {
  let meta = null;
  let cinemas = null;

  try {
    [meta, cinemas] = await Promise.all([
      fetchCityMeta("lagos", true),
      fetchCinemas({ city: "lagos" }, true),
    ]);
  } catch {
    // Client query handles retry gracefully
  }

  return (
    <SiteShell activeNav="cinemas">
      <CinemasDirectoryClient initialMeta={meta} initialCinemas={cinemas} />
    </SiteShell>
  );
}
