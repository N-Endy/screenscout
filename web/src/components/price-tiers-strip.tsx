"use client";

import { Tag } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import type { CinemaPriceTierDto } from "@/lib/types";
import { formatNaira } from "@/lib/utils";

export function PublishedPriceTiersGrid({
  tiers,
  title = "Published Format & Seat-Tier Rates",
}: {
  tiers: CinemaPriceTierDto[];
  title?: string;
}) {
  if (tiers.length === 0) {
    return null;
  }

  return (
    <div className="rounded-xl border border-emerald-200 bg-emerald-50/70 p-3.5 space-y-2.5">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-1.5 text-xs font-semibold text-emerald-950">
          <Tag className="h-3.5 w-3.5 text-emerald-700" />
          <span>{title}</span>
        </div>
        <span className="text-[11px] text-emerald-900">
          Live-feed tier rates ·{" "}
          <a
            href={tiers[0].sourceUrl}
            target="_blank"
            rel="noopener noreferrer"
            className="underline underline-offset-2 hover:text-emerald-950"
          >
            verify on cinema site
          </a>
        </span>
      </div>

      <div className="grid gap-2 sm:grid-cols-2 lg:grid-cols-4">
        {tiers.map((tier, idx) => (
          <div
            key={`${tier.format}-${tier.label}-${idx}`}
            className="flex items-center justify-between gap-2 rounded-lg border border-emerald-200/80 bg-white px-3 py-2"
          >
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-1">
                <Badge variant="secondary" className="px-1.5 py-0 text-[10px]">
                  {tier.format}
                </Badge>
                {tier.conditionNote && (
                  <span className="text-[10px] font-medium text-emerald-800">
                    {tier.conditionNote}
                  </span>
                )}
              </div>
              <p className="mt-0.5 truncate text-xs font-medium text-zinc-800">
                {tier.label}
              </p>
            </div>
            <span className="shrink-0 text-sm font-bold text-zinc-950">
              {formatNaira(tier.priceKobo)}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}
