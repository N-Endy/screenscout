"use client";

import { AlertTriangle } from "lucide-react";
import Link from "next/link";
import { Button } from "@/components/ui/button";

export default function GlobalError({
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <div className="min-h-screen flex items-center justify-center bg-zinc-50 px-4">
      <div className="max-w-md w-full rounded-2xl border border-zinc-200 bg-white p-6 text-center shadow-xs space-y-3">
        <AlertTriangle className="mx-auto h-8 w-8 text-amber-600" />
        <h1 className="text-lg font-bold text-zinc-950">
          Something went wrong
        </h1>
        <p className="text-xs text-zinc-600">
          We hit an unexpected error loading this page. Try again or return to Lagos showtimes.
        </p>
        <div className="flex justify-center gap-2 pt-1">
          <Button onClick={reset} size="sm">
            Try again
          </Button>
          <Link
            href="/"
            className="inline-flex h-8 items-center rounded-lg border border-zinc-200 px-3 text-xs font-medium text-zinc-800 hover:bg-zinc-50"
          >
            Go home
          </Link>
        </div>
      </div>
    </div>
  );
}
