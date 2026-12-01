"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { Bell, CheckCircle2, Mail, Smartphone, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { createAlertSubscription, fetchVapidPublicKey } from "@/lib/api";
import { getCityDisplayName } from "@/lib/cities";
import type { AreaDto } from "@/lib/types";

function urlBase64ToUint8Array(base64String: string): Uint8Array<ArrayBuffer> {
  const padding = "=".repeat((4 - (base64String.length % 4)) % 4);
  const base64 = (base64String + padding).replaceAll("-", "+").replaceAll("_", "/");
  const rawData = window.atob(base64);
  const buffer = new ArrayBuffer(rawData.length);
  const outputArray = new Uint8Array(buffer);
  for (let i = 0; i < rawData.length; ++i) {
    outputArray[i] = rawData.charCodeAt(i);
  }
  return outputArray;
}

export function NotifyMeModal({
  citySlug = "lagos",
  movieId,
  movieSlug,
  movieTitle,
  areas,
  onClose,
}: {
  citySlug?: string;
  movieId: string;
  movieSlug: string;
  movieTitle: string;
  areas: AreaDto[];
  onClose: () => void;
}) {
  const cityName = getCityDisplayName(citySlug);
  const [channel, setChannel] = useState<"Email" | "WebPush" | "Both">("Email");
  const [email, setEmail] = useState("");
  const [areaSlug, setAreaSlug] = useState("");
  const [maxPriceNgn, setMaxPriceNgn] = useState("");
  const [vapidPublicKey, setVapidPublicKey] = useState<string | null>(null);
  const [pushAvailable, setPushAvailable] = useState(false);
  const [status, setStatus] = useState<"idle" | "submitting" | "done" | "error">("idle");
  const [errorMsg, setErrorMsg] = useState("");
  const [unsubscribeToken, setUnsubscribeToken] = useState("");

  useEffect(() => {
    const browserSupportsPush =
      typeof window !== "undefined" &&
      "serviceWorker" in navigator &&
      "PushManager" in window &&
      "Notification" in window;

    fetchVapidPublicKey()
      .then((res) => {
        if (res.enabled && res.publicKey && browserSupportsPush) {
          setVapidPublicKey(res.publicKey);
          setPushAvailable(true);
        }
      })
      .catch(() => {
        // Email fallback stays active
      });
  }, []);

  async function subscribeBrowserPush(): Promise<{
    endpoint: string;
    keys: { p256dh: string; auth: string };
  }> {
    if (!vapidPublicKey) {
      throw new Error("Browser push keys are not configured on this server. Use Email alerts instead.");
    }

    const permission = await Notification.requestPermission();
    if (permission !== "granted") {
      throw new Error("Notification permission was not granted.");
    }

    const registration = await navigator.serviceWorker.register("/sw.js");
    await navigator.serviceWorker.ready;

    const existing = await registration.pushManager.getSubscription();
    const subscription =
      existing ??
      (await registration.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: urlBase64ToUint8Array(vapidPublicKey),
      }));

    const json = subscription.toJSON();
    if (!json.endpoint || !json.keys?.p256dh || !json.keys?.auth) {
      throw new Error("Browser returned an incomplete push subscription.");
    }

    return {
      endpoint: json.endpoint,
      keys: { p256dh: json.keys.p256dh, auth: json.keys.auth },
    };
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setStatus("submitting");
    setErrorMsg("");

    try {
      let pushSubscription:
        | { endpoint: string; keys: { p256dh: string; auth: string } }
        | undefined;

      if (channel === "WebPush" || channel === "Both") {
        pushSubscription = await subscribeBrowserPush();
      }

      const parsedPrice = maxPriceNgn.trim() ? Number(maxPriceNgn.trim()) : undefined;
      const result = await createAlertSubscription({
        citySlug,
        movieId,
        movieSlug,
        areaSlug: areaSlug || undefined,
        maxPriceNgn:
          parsedPrice && Number.isFinite(parsedPrice) && parsedPrice > 0
            ? Math.round(parsedPrice)
            : undefined,
        channel,
        email: channel === "Email" || channel === "Both" ? email.trim() : undefined,
        pushSubscription,
      });

      setUnsubscribeToken(result.unsubscribeToken);
      setStatus("done");
    } catch (err) {
      setStatus("error");
      setErrorMsg(err instanceof Error ? err.message : "Failed to create alert.");
    }
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-end justify-center bg-black/40 p-0 sm:items-center sm:p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="notify-dialog-title"
    >
      <div className="w-full max-w-md rounded-t-2xl bg-white p-5 shadow-xl sm:rounded-2xl">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h3 id="notify-dialog-title" className="text-base font-semibold text-zinc-950">
              Notify me for {movieTitle}
            </h3>
            <p className="mt-0.5 text-xs text-zinc-500">
              Get pinged when tickets open, sold-out slots reopen, or prices drop. No account needed.
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="rounded-lg p-1.5 text-zinc-500 hover:bg-zinc-100"
            aria-label="Close dialog"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {status === "done" ? (
          <div className="mt-4 space-y-4">
            <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-3.5 text-sm text-emerald-950">
              <div className="flex items-center gap-2 font-semibold">
                <CheckCircle2 className="h-4 w-4 text-emerald-700" />
                Alert saved
              </div>
              <p className="mt-1 text-xs text-emerald-900">
                We&apos;ll notify you as soon as matching showtimes appear in {cityName}.
              </p>
            </div>
            <div className="flex items-center justify-between text-xs text-zinc-500">
              <Link
                href={`/alerts/unsubscribe?token=${encodeURIComponent(unsubscribeToken)}`}
                className="underline hover:text-zinc-900"
              >
                Manage / unsubscribe link
              </Link>
              <Button onClick={onClose} size="sm">
                Done
              </Button>
            </div>
          </div>
        ) : (
          <form onSubmit={handleSubmit} className="mt-4 space-y-3">
            <div className="grid grid-cols-2 gap-2">
              <button
                type="button"
                onClick={() => setChannel("Email")}
                className={`flex items-center justify-center gap-1.5 rounded-xl border px-3 py-2 text-xs font-medium ${
                  channel === "Email"
                    ? "border-zinc-900 bg-zinc-900 text-white"
                    : "border-zinc-200 bg-white text-zinc-700"
                }`}
              >
                <Mail className="h-3.5 w-3.5" />
                Email
              </button>
              <button
                type="button"
                disabled={!pushAvailable}
                onClick={() => setChannel("WebPush")}
                className={`flex items-center justify-center gap-1.5 rounded-xl border px-3 py-2 text-xs font-medium disabled:opacity-50 ${
                  channel === "WebPush"
                    ? "border-zinc-900 bg-zinc-900 text-white"
                    : "border-zinc-200 bg-white text-zinc-700"
                }`}
              >
                <Smartphone className="h-3.5 w-3.5" />
                Browser Push
              </button>
            </div>

            {!pushAvailable && (
              <p className="text-[11px] text-zinc-500">
                On iPhone/iPad Safari, tap Share → Add to Home Screen to unlock Browser Push, or use Email alerts above.
              </p>
            )}

            {(channel === "Email" || channel === "Both") && (
              <div>
                <label htmlFor="alert-email" className="block text-xs font-medium text-zinc-700">
                  Email address
                </label>
                <Input
                  id="alert-email"
                  type="email"
                  required
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                  placeholder="you@example.com"
                  className="mt-1"
                />
              </div>
            )}

            <div className="grid grid-cols-2 gap-2">
              <div>
                <label htmlFor="alert-area" className="block text-xs font-medium text-zinc-700">
                  {cityName} area
                </label>
                <select
                  id="alert-area"
                  value={areaSlug}
                  onChange={(e) => setAreaSlug(e.target.value)}
                  className="mt-1 h-10 w-full rounded-xl border border-zinc-200 bg-white px-2.5 text-xs text-zinc-800"
                >
                  <option value="">Any {cityName} area</option>
                  {areas.map((a) => (
                    <option key={a.slug} value={a.slug}>
                      {a.name}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label htmlFor="alert-max-price" className="block text-xs font-medium text-zinc-700">
                  Max price (₦, optional)
                </label>
                <Input
                  id="alert-max-price"
                  type="number"
                  min={500}
                  step={500}
                  value={maxPriceNgn}
                  onChange={(e) => setMaxPriceNgn(e.target.value)}
                  placeholder="e.g. 7000"
                  className="mt-1"
                />
              </div>
            </div>

            {status === "error" && (
              <p className="text-xs text-rose-700">{errorMsg}</p>
            )}

            <div className="flex gap-2 pt-1">
              <Button type="button" variant="outline" onClick={onClose} className="flex-1">
                Cancel
              </Button>
              <Button type="submit" disabled={status === "submitting"} className="flex-1">
                <Bell className="h-3.5 w-3.5" />
                {status === "submitting" ? "Saving..." : "Notify me"}
              </Button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
