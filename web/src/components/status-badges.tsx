import { AlertTriangle, CheckCircle2, Clock } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import type { FreshnessDto } from "@/lib/types";
import { formatFreshnessLabel } from "@/lib/utils";

export function AvailabilityBadge({ status }: { status: string }) {
  switch (status) {
    case "Available":
      return (
        <Badge variant="success" className="gap-1">
          <CheckCircle2 className="h-3 w-3" />
          Available
        </Badge>
      );
    case "Limited":
      return (
        <Badge variant="warning" className="gap-1">
          <AlertTriangle className="h-3 w-3" />
          Limited
        </Badge>
      );
    case "SoldOut":
      return <Badge variant="danger">Sold Out</Badge>;
    default:
      return <Badge variant="secondary">Check cinema</Badge>;
  }
}

export function FreshnessBadge({ freshness }: { freshness: FreshnessDto }) {
  const label = formatFreshnessLabel(freshness);

  if (freshness.stalenessLevel === "expired" || freshness.stalenessLevel === "stale_warning") {
    return (
      <span className="inline-flex items-center gap-1 text-xs font-medium text-amber-700">
        <AlertTriangle className="h-3.5 w-3.5 shrink-0" />
        {label}
      </span>
    );
  }

  return (
    <span className="inline-flex items-center gap-1 text-xs text-zinc-500">
      <Clock className="h-3 w-3 shrink-0 text-emerald-600" />
      {label}
    </span>
  );
}
