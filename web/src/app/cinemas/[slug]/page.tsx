import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { CinemaDetailClient } from "@/components/cinema-detail-client";
import { SiteShell } from "@/components/site-shell";
import { ApiError, fetchCinemaDetail } from "@/lib/api";

export const dynamic = "force-dynamic";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ slug: string }>;
}): Promise<Metadata> {
  const { slug } = await params;
  try {
    const detail = await fetchCinemaDetail(slug, {}, true);
    return {
      title: `${detail.cinema.name} Showtimes & Ticket Prices | ScreenScout`,
      description: `Check live movie showtimes, ticket prices, and directions for ${detail.cinema.name} (${detail.cinema.area.name}, Lagos).`,
    };
  } catch {
    return {
      title: "Cinema Showtimes in Lagos | ScreenScout",
    };
  }
}

export default async function CinemaDetailPage({
  params,
}: {
  params: Promise<{ slug: string }>;
}) {
  const { slug } = await params;

  let detail = null;
  try {
    detail = await fetchCinemaDetail(slug, {}, true);
  } catch (err) {
    if (err instanceof ApiError && err.status === 404) {
      notFound();
    }
  }

  return (
    <SiteShell activeNav="cinemas">
      <CinemaDetailClient slug={slug} initialDetail={detail} />
    </SiteShell>
  );
}
