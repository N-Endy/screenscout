import type { Metadata } from "next";
import Link from "next/link";
import { SiteShell } from "@/components/site-shell";

export const metadata: Metadata = {
  title: "Privacy Policy | ScreenScout",
  description: "How ScreenScout handles location, alert subscriptions, and issue reports.",
};

export default function PrivacyPage() {
  return (
    <SiteShell>
      <article className="mx-auto max-w-2xl rounded-2xl border border-zinc-200 bg-white p-6 shadow-xs space-y-5 sm:p-8">
        <div>
          <h1 className="text-xl font-bold tracking-tight text-zinc-950 sm:text-2xl">
            Privacy Policy
          </h1>
          <p className="mt-1 text-xs text-zinc-500">
            Last updated: November 26, 2026
          </p>
        </div>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">1. No User Accounts</h2>
          <p>
            ScreenScout does not require registration, passwords, or payment details to browse Lagos showtimes or compare prices.
          </p>
        </section>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">2. Location Data</h2>
          <p>
            If you click &ldquo;Near me&rdquo; or &ldquo;Use my location&rdquo;, your browser shares approximate coordinates strictly to calculate distances to Lagos cinemas for that query. We do not store your GPS history.
          </p>
        </section>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">3. Ticket Alerts &amp; Unsubscribe</h2>
          <p>
            If you subscribe to &ldquo;Notify me&rdquo; alerts, we store your chosen email address and/or browser Web Push subscription endpoint solely to send showtime or price alerts for the movie you selected. Every alert includes a one-click unsubscribe link.
          </p>
        </section>

        <section className="space-y-2 text-sm text-zinc-700 leading-relaxed">
          <h2 className="text-base font-semibold text-zinc-950">4. Abuse Prevention &amp; Click Logs</h2>
          <p>
            Issue reports store a one-way salted SHA-256 hash of the requester&apos;s IP address to prevent spam. Outbound booking clicks record anonymous showtime-level counts without personal identifiers.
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
