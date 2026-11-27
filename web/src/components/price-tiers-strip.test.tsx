// @vitest-environment jsdom
import "@testing-library/jest-dom/vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { FormatFilterPills } from "./format-filter-pills";
import { PublishedPriceTiersGrid } from "./price-tiers-strip";

describe("FormatFilterPills", () => {
  it("renders format options and toggles selection", () => {
    const onSelect = vi.fn();
    render(
      <FormatFilterPills
        formats={["2D", "IMAX", "VIP"]}
        selectedFormat="IMAX"
        onSelect={onSelect}
      />,
    );

    expect(screen.getByRole("button", { name: "All formats" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "IMAX" })).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "IMAX" }));
    expect(onSelect).toHaveBeenCalledWith("");

    fireEvent.click(screen.getByRole("button", { name: "VIP" }));
    expect(onSelect).toHaveBeenCalledWith("VIP");
  });

  it("renders nothing when formats list is empty", () => {
    const { container } = render(
      <FormatFilterPills formats={[]} selectedFormat="" onSelect={() => {}} />,
    );
    expect(container.firstChild).toBeNull();
  });
});

describe("PublishedPriceTiersGrid", () => {
  it("renders structured cinema price tiers with format badge, condition, and Naira amount", () => {
    render(
      <PublishedPriceTiersGrid
        tiers={[
          {
            format: "IMAX",
            seatTier: null,
            label: "IMAX Standard",
            priceKobo: 1200000,
            priceKind: "BaseTicket",
            conditionNote: null,
            sourceUrl: "https://filmhouseng.com",
            lastVerifiedAt: "2026-11-27T10:00:00Z",
          },
          {
            format: "2D",
            seatTier: "Student / Corper",
            label: "Student / Corper",
            priceKobo: 400000,
            priceKind: "Promo",
            conditionNote: "Mon-Thu only",
            sourceUrl: "https://filmhouseng.com",
            lastVerifiedAt: "2026-11-27T10:00:00Z",
          },
        ]}
      />,
    );

    expect(screen.getByText("Published Format & Seat-Tier Rates")).toBeInTheDocument();
    expect(screen.getByText("IMAX Standard")).toBeInTheDocument();
    expect(screen.getByText("₦12,000")).toBeInTheDocument();
    expect(screen.getByText("Student / Corper")).toBeInTheDocument();
    expect(screen.getByText("Mon-Thu only")).toBeInTheDocument();
    expect(screen.getByText("₦4,000")).toBeInTheDocument();
  });
});
