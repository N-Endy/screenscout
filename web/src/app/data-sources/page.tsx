import type { Metadata } from "next";
import Link from "next/link";
import { SiteShell } from "@/components/site-shell";

export const metadata: Metadata = {
  title: "Data Sources & Price Accuracy | ScreenScout",
  description:
    "How ScreenScout collects Lagos cinema showtimes, ticket prices, and availability, and how freshness timestamps work.",
};

export default function DataSourcesPage() {
  return (
    <SiteShell>
      <article className="mx-auto max-w-2xl rounded-2xl border border-zinc-200 bg-white p-6 shadow-xs space-y-5 sm:p-8">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
            Data Sources &amp; Freshness Disclaimer
          </h1>
          <p className="mt-1 text-xs text-zinc-500">
            Last updated: November 26, 2026
          </p>
        </div>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">
            1. Independent Aggregator (Not a Ticket Seller)
          </h2>
          <p>
            ScreenScout does not sell movie tickets, collect ticket payments, or issue QR codes. Every &ldquo;Book on site&rdquo; link sends you directly to the official booking portal operated by that cinema chain.
          </p>
        </section>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">
            2. Where Listings Come From
          </h2>
          <p>
            Showtimes, formats, and published ticket prices are collected periodically from public Lagos cinema schedules (including Genesis Cinemas, Silverbird Cinemas, Blue Pictures Cinema, and Filmhouse published pricing pages).
          </p>
          <p>
            When a cinema&apos;s public schedule omits per-showtime Naira pricing, ScreenScout displays <strong>&ldquo;Price on cinema site&rdquo;</strong> rather than guessing. When prices reflect published base ranges or bundled snack tiers, we label them accordingly.
          </p>
        </section>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">
            3. Freshness &amp; Availability
          </h2>
          <ul className="list-disc pl-5 space-y-1">
            <li><strong>Checked &lt; 2h ago:</strong> Recently verified against the cinema&apos;s public schedule.</li>
            <li><strong>May be outdated (2–12h):</strong> Shown with an amber warning; confirm live seats at checkout.</li>
            <li><strong>Stale (&gt; 12h):</strong> Demoted from cheapest ranking and availability is treated as unknown.</li>
          </ul>
          <p className="pt-1">
            If you spot a wrong price or a sold-out screening, use the <strong>Report issue</strong> button on any showtime card.
          </p>
        </section>

        <div className="pt-2">
          <Link href="/" className="text-xs font-semibold text-zinc-900 underline">
            ← Back to Lagos showtimes
          </Link>
        </div>
      </article>
    </SiteShell>
  );
}
