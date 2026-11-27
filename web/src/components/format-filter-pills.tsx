"use client";

export function FormatFilterPills({
  formats,
  selectedFormat,
  onSelect,
  className = "",
}: {
  formats: string[];
  selectedFormat: string;
  onSelect: (fmt: string) => void;
  className?: string;
}) {
  if (formats.length === 0) {
    return null;
  }

  return (
    <div
      className={`flex gap-1.5 overflow-x-auto pb-1 ${className}`}
      role="group"
      aria-label="Filter by screen format or seat tier"
    >
      <button
        type="button"
        onClick={() => onSelect("")}
        className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium transition-colors ${
          selectedFormat === ""
            ? "border-zinc-900 bg-zinc-900 text-white"
            : "border-zinc-200 bg-white text-zinc-700 hover:bg-zinc-50"
        }`}
      >
        All formats
      </button>
      {formats.map((fmt) => (
        <button
          key={fmt}
          type="button"
          onClick={() => onSelect(selectedFormat === fmt ? "" : fmt)}
          className={`shrink-0 rounded-full border px-3 py-1 text-xs font-medium transition-colors ${
            selectedFormat === fmt
              ? "border-zinc-900 bg-zinc-900 text-white"
              : "border-zinc-200 bg-white text-zinc-700 hover:bg-zinc-50"
          }`}
        >
          {fmt}
        </button>
      ))}
    </div>
  );
}
