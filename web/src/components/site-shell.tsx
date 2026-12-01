import Link from "next/link";
import { Ticket } from "lucide-react";
import { CitySwitcher } from "@/components/city-switcher";
import { getCityDisplayName, withCityQuery } from "@/lib/cities";

export function SiteShell({
  children,
  activeNav,
  citySlug = "lagos",
}: {
  children: React.ReactNode;
  activeNav?: "movies" | "cinemas" | "analytics";
  citySlug?: string;
}) {
  const cityName = getCityDisplayName(citySlug);

  return (
    <div className="min-h-screen flex flex-col bg-zinc-50 text-zinc-950">
      <a
        href="#main-content"
        className="sr-only focus:not-sr-only focus:fixed focus:left-3 focus:top-3 focus:z-50 focus:rounded-lg focus:bg-zinc-900 focus:px-3 focus:py-2 focus:text-xs focus:font-semibold focus:text-white"
      >
        Skip to main content
      </a>

      <header className="sticky top-0 z-30 border-b border-zinc-200 bg-white/95 backdrop-blur-xs">
        <div className="mx-auto flex max-w-5xl items-center justify-between gap-2 px-3 py-2.5 sm:px-6 sm:py-3">
          <Link href={withCityQuery("/", citySlug)} className="flex min-w-0 items-center gap-2">
            <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-xl bg-zinc-900 text-white sm:h-9 sm:w-9">
              <Ticket className="h-4 w-4 sm:h-5 sm:w-5" />
            </div>
            <div className="min-w-0">
              <span className="block truncate text-sm font-bold tracking-tight text-zinc-950 leading-none sm:text-base">
                ScreenScout
              </span>
              <span className="hidden truncate text-[11px] text-zinc-500 mt-0.5 sm:block">
                {cityName} Ticket Finder
              </span>
            </div>
          </Link>

          <nav className="flex shrink-0 items-center gap-1 sm:gap-2.5" aria-label="Primary">
            <Link
              href={withCityQuery("/", citySlug)}
              className={`rounded-lg px-2 py-1 text-xs font-medium transition-colors sm:px-2.5 sm:py-1.5 sm:text-sm ${
                activeNav === "movies"
                  ? "bg-zinc-900 text-white"
                  : "text-zinc-600 hover:bg-zinc-100"
              }`}
            >
              Movies
            </Link>
            <Link
              href={withCityQuery("/cinemas", citySlug)}
              className={`rounded-lg px-2 py-1 text-xs font-medium transition-colors sm:px-2.5 sm:py-1.5 sm:text-sm ${
                activeNav === "cinemas"
                  ? "bg-zinc-900 text-white"
                  : "text-zinc-600 hover:bg-zinc-100"
              }`}
            >
              Cinemas
            </Link>
            <CitySwitcher citySlug={citySlug} />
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
            ScreenScout aggregates public Nigerian cinema showtimes &amp; prices. We do not sell tickets — bookings happen on each cinema&apos;s official site.
          </p>
          <div className="flex flex-wrap items-center gap-3 shrink-0 font-medium text-zinc-600">
            <Link href={withCityQuery("/analytics", citySlug)} className="hover:text-zinc-950 hover:underline">
              Analytics
            </Link>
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
