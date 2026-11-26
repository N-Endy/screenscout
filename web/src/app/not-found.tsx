import Link from "next/link";
import { SiteShell } from "@/components/site-shell";

export default function NotFoundPage() {
  return (
    <SiteShell>
      <div className="mx-auto max-w-md rounded-2xl border border-zinc-200 bg-white p-8 text-center shadow-xs space-y-3">
        <h1 className="text-xl font-bold text-zinc-950">Page not found</h1>
        <p className="text-xs text-zinc-600">
          That movie, cinema, or page could not be found. Browse live Lagos showtimes instead.
        </p>
        <div className="flex justify-center gap-2 pt-2">
          <Link
            href="/"
            className="inline-flex h-9 items-center rounded-xl bg-zinc-900 px-4 text-xs font-semibold text-white hover:bg-zinc-800"
          >
            Browse movies
          </Link>
          <Link
            href="/cinemas"
            className="inline-flex h-9 items-center rounded-xl border border-zinc-200 px-4 text-xs font-medium text-zinc-800 hover:bg-zinc-50"
          >
            Lagos cinemas
          </Link>
        </div>
      </div>
    </SiteShell>
  );
}
