import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { NotifyMeModal } from "./notify-me-modal";

describe("NotifyMeModal", () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it("submits an Email alert subscription and renders unsubscribe link", async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes("/vapid-public-key")) {
        return new Response(
          JSON.stringify({ enabled: false, publicKey: null }),
          { status: 200, headers: { "Content-Type": "application/json" } }
        );
      }
      if (url.endsWith("/api/v1/alerts")) {
        return new Response(
          JSON.stringify({
            id: "alert-1",
            movieSlug: "avengers-doomsday",
            movieTitle: "Avengers: Doomsday",
            channel: "Email",
            unsubscribeToken: "abc123token",
          }),
          { status: 201, headers: { "Content-Type": "application/json" } }
        );
      }
      return new Response("{}", { status: 404 });
    });

    vi.stubGlobal("fetch", fetchMock);

    render(
      <NotifyMeModal
        movieId="m-doomsday"
        movieSlug="avengers-doomsday"
        movieTitle="Avengers: Doomsday"
        areas={[
          {
            slug: "vi-ikoyi",
            name: "Victoria Island & Ikoyi",
            centerLat: 6.4281,
            centerLng: 3.4219,
            cinemaCount: 4,
          },
        ]}
        onClose={() => {}}
      />
    );

    const emailInput = screen.getByLabelText("Email address");
    fireEvent.change(emailInput, { target: { value: "fan@example.com" } });
    fireEvent.click(screen.getByRole("button", { name: /notify me/i }));

    await waitFor(() => {
      expect(screen.getByText("Alert saved")).toBeInTheDocument();
    });

    const unsubLink = screen.getByText(/unsubscribe link/i);
    expect(unsubLink).toHaveAttribute(
      "href",
      "/alerts/unsubscribe?token=abc123token"
    );
  });
});
