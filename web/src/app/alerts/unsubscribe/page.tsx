"use client";

import { Suspense, useEffect, useState } from "react";
import Link from "next/link";
import { useSearchParams } from "next/navigation";
import { CheckCircle2, AlertTriangle } from "lucide-react";
import { SiteShell } from "@/components/site-shell";
import { unsubscribeAlert } from "@/lib/api";

function UnsubscribeContent() {
  const params = useSearchParams();
  const token = params.get("token") ?? "";
  const [state, setState] = useState<"loading" | "done" | "error">("loading");
  const [message, setMessage] = useState("");

  useEffect(() => {
    if (!token) {
      return;
    }

    let cancelled = false;
    unsubscribeAlert(token)
      .then(() => {
        if (!cancelled) setState("done");
      })
      .catch((err) => {
        if (!cancelled) {
          setState("error");
          setMessage(err instanceof Error ? err.message : "Could not unsubscribe.");
        }
      });

    return () => {
      cancelled = true;
    };
  }, [token]);

  if (!token) {
    return (
      <div className="mx-auto max-w-md rounded-2xl border border-zinc-200 bg-white p-6 text-center shadow-xs">
        <div className="space-y-3">
          <AlertTriangle className="mx-auto h-8 w-8 text-amber-600" />
          <h1 className="text-lg font-bold text-zinc-950">Could not unsubscribe</h1>
          <p className="text-xs text-zinc-600">Missing unsubscribe token.</p>
          <Link
            href="/"
            className="inline-flex h-9 items-center rounded-xl border border-zinc-200 px-4 text-xs font-medium text-zinc-800"
          >
            Go home
          </Link>
        </div>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-md rounded-2xl border border-zinc-200 bg-white p-6 text-center shadow-xs">
      {state === "loading" && (
        <p className="text-sm text-zinc-600">Turning off your ticket alert...</p>
      )}
      {state === "done" && (
        <div className="space-y-3">
          <CheckCircle2 className="mx-auto h-8 w-8 text-emerald-700" />
          <h1 className="text-lg font-bold text-zinc-950">Alert unsubscribed</h1>
          <p className="text-xs text-zinc-600">
            You will no longer receive notifications for this subscription.
          </p>
          <Link
            href="/"
            className="inline-flex h-9 items-center rounded-xl bg-zinc-900 px-4 text-xs font-semibold text-white"
          >
            Back to Lagos showtimes
          </Link>
        </div>
      )}
      {state === "error" && (
        <div className="space-y-3">
          <AlertTriangle className="mx-auto h-8 w-8 text-amber-600" />
          <h1 className="text-lg font-bold text-zinc-950">Could not unsubscribe</h1>
          <p className="text-xs text-zinc-600">{message}</p>
          <Link
            href="/"
            className="inline-flex h-9 items-center rounded-xl border border-zinc-200 px-4 text-xs font-medium text-zinc-800"
          >
            Go home
          </Link>
        </div>
      )}
    </div>
  );
}

export default function UnsubscribePage() {
  return (
    <SiteShell>
      <Suspense fallback={<div className="text-center text-sm text-zinc-500">Loading...</div>}>
        <UnsubscribeContent />
      </Suspense>
    </SiteShell>
  );
}
