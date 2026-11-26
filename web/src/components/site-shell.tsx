import Link from "next/link";
import { MapPin, Ticket } from "lucide-react";
import { Badge } from "@/components/ui/badge";

export function SiteShell({
  children,
  activeNav,
}: {
  children: React.ReactNode;
  activeNav?: "movies" | "cinemas";
}) {
  return (
    <div className="min-h-screen flex flex-col bg-zinc-50 text-zinc-950">
      <a
        href="#main-content"
        className="sr-only focus:not-sr-only focus:fixed focus:left-3 focus:top-3 focus:z-50 focus:rounded-lg focus:bg-zinc-900 focus:px-3 focus:py-2 focus:text-xs focus:font-semibold focus:text-white"
      >
        Skip to main content
      </a>

      <header className="sticky top-0 z-30 border-b border-zinc-200 bg-white/95 backdrop-blur-xs">
        <div className="mx-auto flex max-w-5xl items-center justify-between gap-3 px-4 py-3 sm:px-6">
          <Link href="/" className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-zinc-900 text-white">
              <Ticket className="h-5 w-5" />
            </div>
            <div>
              <span className="block text-base font-bold tracking-tight text-zinc-950 leading-none">
                ScreenScout
              </span>
              <span className="block text-[11px] text-zinc-500 mt-0.5">
                Lagos Ticket Finder
              </span>
            </div>
          </Link>

          <nav className="flex items-center gap-2 sm:gap-3" aria-label="Primary">
            <Link
              href="/"
              className={`rounded-lg px-2.5 py-1.5 text-xs font-medium transition-colors sm:text-sm ${
                activeNav === "movies"
                  ? "bg-zinc-900 text-white"
                  : "text-zinc-600 hover:bg-zinc-100"
              }`}
            >
              Movies
            </Link>
            <Link
              href="/cinemas"
              className={`rounded-lg px-2.5 py-1.5 text-xs font-medium transition-colors sm:text-sm ${
                activeNav === "cinemas"
                  ? "bg-zinc-900 text-white"
                  : "text-zinc-600 hover:bg-zinc-100"
              }`}
            >
              Cinemas
            </Link>
            <Badge variant="outline" className="hidden gap-1 sm:inline-flex">
              <MapPin className="h-3 w-3" />
              Lagos · NGN (₦)
            </Badge>
          </nav>
        </div>
      </header>

      <main
        id="main-content"
        className="mx-auto w-full max-w-5xl flex-1 px-4 py-5 sm:px-6 sm:py-7"
      >
        {children}
      </main>

      <footer className="border-t border-zinc-200 bg-white">
        <div className="mx-auto flex max-w-5xl flex-col gap-3 px-4 py-5 text-xs text-zinc-500 sm:flex-row sm:items-center sm:justify-between sm:px-6">
          <p>
            ScreenScout aggregates public Lagos cinema showtimes &amp; prices. We do not sell tickets — bookings happen on each cinema&apos;s official site.
          </p>
          <div className="flex flex-wrap items-center gap-3 shrink-0 font-medium text-zinc-600">
            <Link href="/data-sources" className="hover:text-zinc-950 hover:underline">
              Data sources
            </Link>
            <Link href="/privacy" className="hover:text-zinc-950 hover:underline">
              Privacy
            </Link>
            <Link href="/terms" className="hover:text-zinc-950 hover:underline">
              Terms
            </Link>
            <span className="text-zinc-400">·</span>
            <span>WAT (Africa/Lagos)</span>
          </div>
        </div>
      </footer>
    </div>
  );
}
