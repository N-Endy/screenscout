// @vitest-environment jsdom
import "@testing-library/jest-dom/vitest";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { CitySwitcher } from "./city-switcher";
import { OutboundAnalyticsClient } from "./outbound-analytics-client";
import { getCityDisplayName, normalizeCitySlug, withCityQuery } from "@/lib/cities";

describe("City helpers & CitySwitcher", () => {
  it("normalizes supported Nigerian city slugs and formats city query links", () => {
    expect(normalizeCitySlug("Abuja")).toBe("abuja");
    expect(normalizeCitySlug("port-harcourt")).toBe("port-harcourt");
    expect(normalizeCitySlug("unknown-city")).toBe("lagos");
    expect(getCityDisplayName("port-harcourt")).toBe("Port Harcourt");
    expect(withCityQuery("/cinemas", "lagos")).toBe("/cinemas");
    expect(withCityQuery("/cinemas", "abuja")).toBe("/cinemas?city=abuja");
  });

  it("renders city options in CitySwitcher", () => {
    render(<CitySwitcher citySlug="abuja" />);
    const select = screen.getByLabelText("Select city") as HTMLSelectElement;
    expect(select.value).toBe("abuja");
    expect(screen.getByRole("option", { name: /Abuja/ })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: /Port Harcourt/ })).toBeInTheDocument();
    expect(screen.getByRole("option", { name: /Ibadan/ })).toBeInTheDocument();
  });
});

describe("OutboundAnalyticsClient", () => {
  it("renders chain click bars and top cinemas when data is present", () => {
    const qc = new QueryClient();
    render(
      <QueryClientProvider client={qc}>
        <OutboundAnalyticsClient
          citySlug="lagos"
          initialData={{
            days: 30,
            city: "lagos",
            totalClicks: 14,
            byChain: [
              { chainName: "Silverbird", clicks: 9 },
              { chainName: "Genesis", clicks: 5 },
            ],
            byCity: [{ citySlug: "lagos", cityName: "Lagos", clicks: 14 }],
            byFormat: [{ format: "2D", clicks: 10 }, { format: "VIP", clicks: 4 }],
            topCinemas: [
              {
                cinemaSlug: "silverbird-galleria-vi",
                cinemaName: "Silverbird Galleria",
                chainName: "Silverbird",
                cityName: "Lagos",
                clicks: 9,
              },
            ],
            daily: [{ date: "2026-12-01", clicks: 14 }],
          }}
        />
      </QueryClientProvider>
    );

    expect(screen.getByText("Outbound Booking Analytics")).toBeInTheDocument();
    expect(screen.getByText("14 total")).toBeInTheDocument();
    expect(screen.getByText("Silverbird")).toBeInTheDocument();
    expect(screen.getByText("Silverbird Galleria")).toBeInTheDocument();
  });
});
