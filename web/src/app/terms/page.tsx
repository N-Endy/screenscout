import type { Metadata } from "next";
import Link from "next/link";
import { SiteShell } from "@/components/site-shell";

export const metadata: Metadata = {
  title: "Terms of Use | ScreenScout",
  description: "Terms of use and accuracy disclaimers for ScreenScout Lagos Ticket Finder.",
};

export default function TermsPage() {
  return (
    <SiteShell>
      <article className="mx-auto max-w-2xl rounded-2xl border border-zinc-200 bg-white p-6 shadow-xs space-y-5 sm:p-8">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
            Terms of Use
          </h1>
          <p className="mt-1 text-xs text-zinc-500">
            Last updated: November 26, 2026
          </p>
        </div>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">1. Informational Service Only</h2>
          <p>
            ScreenScout is an informational movie showtime and ticket-price comparison tool for Lagos cinemas. We are not affiliated with, endorsed by, or acting as a ticketing agent for any cinema chain unless explicitly noted.
          </p>
        </section>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">2. Pricing &amp; Seat Availability</h2>
          <p>
            Cinema schedules, seat availability, convenience fees, and ticket prices can change at any moment—especially during major opening weekends. Always verify the final ticket price, format, screening time, and seat availability on the cinema&apos;s official checkout page before paying.
          </p>
        </section>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">3. Purchases &amp; Refunds</h2>
          <p>
            All ticket purchases, cancellations, and refund requests are governed exclusively by the terms of the cinema or ticketing provider where you complete checkout.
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
