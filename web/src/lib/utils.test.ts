import { describe, expect, it } from "vitest";
import {
  buildWhatsAppShareText,
  formatExperienceLabel,
  formatFreshnessLabel,
  formatLocalDateChip,
  formatNaira,
  formatPriceKindLabel,
} from "./utils";
import type { ShowtimeItemDto } from "./types";

describe("utils", () => {
  it("formats integer kobo into Naira without decimals", () => {
    expect(formatNaira(650000)).toBe("₦6,500");
    expect(formatNaira(1000000)).toBe("₦10,000");
  });

  it("never guesses or displays ₦0 when price is null or undefined", () => {
    expect(formatNaira(null)).toBe("Price on cinema site");
    expect(formatNaira(undefined)).toBe("Price on cinema site");
  });

  it("formats price kinds and freshness levels honestly", () => {
    expect(formatPriceKindLabel("IncludesBundle")).toBe("Includes bundle");
    expect(formatPriceKindLabel("EstimatedRange")).toBe("From (cinema tier)");
    expect(formatPriceKindLabel("Unknown")).toBe("Check cinema site");

    expect(
      formatFreshnessLabel({
        lastVerifiedAt: "2026-11-26T12:00:00Z",
        ageMinutes: 8,
        stalenessLevel: "fresh",
        sourceKey: "genesis",
        sourceUrl: "https://genesiscinemas.com",
      })
    ).toBe("Checked 8m ago");

    expect(
      formatFreshnessLabel({
        lastVerifiedAt: "2026-11-26T08:00:00Z",
        ageMinutes: 240,
        stalenessLevel: "stale_warning",
        sourceKey: "genesis",
        sourceUrl: "https://genesiscinemas.com",
      })
    ).toContain("May be outdated");
  });

  it("formats date chips and builds WhatsApp share snippet", () => {
    expect(formatLocalDateChip("2026-11-26")).toContain("26");

    const sampleShowtime: ShowtimeItemDto = {
      id: "1",
      startsAtUtc: "2026-11-26T17:00:00Z",
      localTime: "18:00",
      localDate: "2026-11-26",
      format: "2D",
      seatTier: "Regular",
      priceKobo: 700000,
      priceKind: "EstimatedRange",
      availabilityStatus: "Available",
      goPath: "/go/1",
      bookingUrl: "https://bluepicturesng.com",
      distanceKm: 2.4,
      freshness: {
        lastVerifiedAt: "2026-11-26T12:00:00Z",
        ageMinutes: 5,
        stalenessLevel: "fresh",
        sourceKey: "blue_pictures",
        sourceUrl: "https://bluepicturesng.com",
      },
      cinema: {
        id: "c1",
        slug: "blue-pictures-onikan",
        name: "Blue Pictures Cinema",
        chainName: "Blue Pictures",
        address: "Lagos City Mall",
        latitude: 6.447,
        longitude: 3.4018,
        area: { slug: "vi-ikoyi", name: "Victoria Island & Ikoyi" },
      },
    };

    const share = buildWhatsAppShareText(
      "Avengers: Doomsday",
      [sampleShowtime],
      "https://doomsday.app/movies/avengers-doomsday"
    );
    expect(share).toContain("Avengers: Doomsday");
    expect(share).toContain("Blue Pictures Cinema");
    expect(share).toContain("₦7,000");
    expect(share).toContain("2.4km");
  });

  it("formats screen experience labels without redundant VIP duplication", () => {
    expect(formatExperienceLabel("VIP", "VIP")).toBe("VIP");
    expect(formatExperienceLabel("VIP", "VVIP")).toBe("VVIP");
    expect(formatExperienceLabel("2D", "Regular")).toBe("2D · Regular");
    expect(formatExperienceLabel("IMAX", null)).toBe("IMAX");
  });
});
