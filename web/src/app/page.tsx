import { Ticket, MapPin, Bell, ShieldCheck } from "lucide-react";
import { Badge } from "@/components/ui/badge";

const LAGOS_CORRIDORS = [
  "Victoria Island & Ikoyi",
  "Lekki & Ajah",
  "Ikeja & Maryland",
  "Yaba & Surulere",
  "Festac & Mainland West",
];

export default function HomePage() {
  return (
    <main className="mx-auto w-full max-w-4xl px-4 py-6 sm:px-6 sm:py-10">
      <header className="flex items-center justify-between gap-3 border-b border-zinc-200 pb-4">
        <div className="flex items-center gap-2.5">
          <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-zinc-900 text-white">
            <Ticket className="h-5 w-5" />
          </div>
          <div>
            <h1 className="text-lg font-semibold tracking-tight text-zinc-950">
              DoomsDay
            </h1>
            <p className="text-xs text-zinc-500">Lagos Cinema Ticket Finder</p>
          </div>
        </div>
        <Badge variant="outline" className="gap-1">
          <MapPin className="h-3 w-3" />
          Lagos · NGN (₦)
        </Badge>
      </header>

      <section className="mt-6 rounded-2xl border border-zinc-200 bg-white p-5 shadow-xs sm:p-8">
        <Badge variant="secondary">MVP Scaffolding · Milestone 1</Badge>
        <h2 className="mt-3 text-2xl font-bold tracking-tight text-zinc-950 sm:text-3xl">
          Find the cheapest available movie tickets in Lagos.
        </h2>
        <p className="mt-2 text-sm leading-relaxed text-zinc-600 sm:text-base">
          Compare live showtimes, ticket prices by format, availability status,
          and cinema locations across Lagos — then book directly on each
          cinema&apos;s official website.
        </p>

        <div className="mt-5 flex flex-wrap gap-2">
          {LAGOS_CORRIDORS.map((area) => (
            <Badge key={area} variant="outline">
              {area}
            </Badge>
          ))}
        </div>

        <div className="mt-6 grid gap-3 sm:grid-cols-2">
          <div className="rounded-xl border border-zinc-200 bg-zinc-50 p-4">
            <div className="flex items-center gap-2 text-sm font-medium text-zinc-900">
              <ShieldCheck className="h-4 w-4 text-emerald-700" />
              Honest Freshness & Provenance
            </div>
            <p className="mt-1 text-xs leading-relaxed text-zinc-600">
              Every showtime displays when it was last verified and whether
              prices exclude mandatory bundles or booking fees.
            </p>
          </div>
          <div className="rounded-xl border border-zinc-200 bg-zinc-50 p-4">
            <div className="flex items-center gap-2 text-sm font-medium text-zinc-900">
              <Bell className="h-4 w-4 text-zinc-900" />
              Release &amp; Reopening Alerts
            </div>
            <p className="mt-1 text-xs leading-relaxed text-zinc-600">
              Web Push and Email notifications for upcoming blockbusters and
              sold-out screening reopenings (coming in Milestone 5).
            </p>
          </div>
        </div>
      </section>
    </main>
  );
}
