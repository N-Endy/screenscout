import type { Metadata } from "next";
import { OutboundAnalyticsClient } from "@/components/outbound-analytics-client";
import { SiteShell } from "@/components/site-shell";
import { fetchOutboundAnalytics } from "@/lib/api";
import { normalizeCitySlug } from "@/lib/cities";

export const dynamic = "force-dynamic";

export const metadata: Metadata = {
  title: "Outbound Booking Analytics | ScreenScout",
  description:
    "Anonymized outbound cinema booking click metrics across Lagos, Abuja, Port Harcourt, and Ibadan.",
};

export default async function AnalyticsPage({
  searchParams,
}: {
  searchParams: Promise<{ city?: string | string[] }>;
}) {
  const sp = await searchParams;
  const citySlug = normalizeCitySlug(sp.city);

  let initialData = null;
  try {
    initialData = await fetchOutboundAnalytics({ city: citySlug, days: 30 }, true);
  } catch {
    // Client query handles retry
  }

  return (
    <SiteShell activeNav="analytics" citySlug={citySlug}>
      <OutboundAnalyticsClient citySlug={citySlug} initialData={initialData} />
    </SiteShell>
  );
}
