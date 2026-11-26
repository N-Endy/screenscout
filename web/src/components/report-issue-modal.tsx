"use client";

import { useState } from "react";
import { Flag, X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { reportShowtimeIssue } from "@/lib/api";

const REPORT_TYPES = [
  { value: "WrongPrice", label: "Wrong ticket price" },
  { value: "SoldOut", label: "Actually sold out" },
  { value: "WrongTime", label: "Wrong showtime" },
  { value: "BrokenLink", label: "Broken booking link" },
] as const;

export function ReportIssueModal({
  showtimeId,
  cinemaName,
  localTime,
  onClose,
}: {
  showtimeId: string;
  cinemaName: string;
  localTime: string;
  onClose: () => void;
}) {
  const [reportType, setReportType] =
    useState<(typeof REPORT_TYPES)[number]["value"]>("WrongPrice");
  const [note, setNote] = useState("");
  const [status, setStatus] = useState<"idle" | "submitting" | "done" | "error">("idle");
  const [errorMsg, setErrorMsg] = useState("");

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setStatus("submitting");
    setErrorMsg("");
    try {
      await reportShowtimeIssue(showtimeId, {
        reportType,
        note: note.trim() || undefined,
      });
      setStatus("done");
    } catch (err) {
      setStatus("error");
      setErrorMsg(err instanceof Error ? err.message : "Could not submit report.");
    }
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-end justify-center bg-black/40 p-0 sm:items-center sm:p-4"
      role="dialog"
      aria-modal="true"
      aria-labelledby="report-dialog-title"
    >
      <div className="w-full max-w-md rounded-t-2xl bg-white p-5 shadow-xl sm:rounded-2xl">
        <div className="flex items-start justify-between gap-3">
          <div>
            <h3 id="report-dialog-title" className="text-base font-semibold text-zinc-950">
              Report an issue
            </h3>
            <p className="mt-0.5 text-xs text-zinc-500">
              {cinemaName} · {localTime} WAT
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
            <p className="rounded-xl bg-emerald-50 p-3 text-sm text-emerald-900">
              Thanks — your report was logged and helps keep Lagos listings accurate.
            </p>
            <Button onClick={onClose} className="w-full">
              Done
            </Button>
          </div>
        ) : (
          <form onSubmit={handleSubmit} className="mt-4 space-y-3">
            <div className="grid grid-cols-2 gap-2">
              {REPORT_TYPES.map((opt) => (
                <button
                  key={opt.value}
                  type="button"
                  onClick={() => setReportType(opt.value)}
                  className={`rounded-xl border px-3 py-2 text-left text-xs font-medium transition-colors ${
                    reportType === opt.value
                      ? "border-zinc-900 bg-zinc-900 text-white"
                      : "border-zinc-200 bg-white text-zinc-700 hover:bg-zinc-50"
                  }`}
                >
                  {opt.label}
                </button>
              ))}
            </div>

            <div>
              <label htmlFor="report-note" className="block text-xs font-medium text-zinc-700">
                Details (optional)
              </label>
              <textarea
                id="report-note"
                rows={2}
                maxLength={500}
                value={note}
                onChange={(e) => setNote(e.target.value)}
                placeholder="e.g., Cinema checkout shows ₦6,500 or sold out"
                className="mt-1 w-full rounded-xl border border-zinc-200 px-3 py-2 text-sm focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-zinc-900"
              />
            </div>

            {status === "error" && (
              <p className="text-xs text-rose-700">{errorMsg}</p>
            )}

            <div className="flex gap-2 pt-1">
              <Button type="button" variant="outline" onClick={onClose} className="flex-1">
                Cancel
              </Button>
              <Button type="submit" disabled={status === "submitting"} className="flex-1">
                <Flag className="h-3.5 w-3.5" />
                {status === "submitting" ? "Sending..." : "Submit"}
              </Button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}
