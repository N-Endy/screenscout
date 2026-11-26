import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { SiteShell } from "./site-shell";

describe("SiteShell", () => {
  it("renders skip link and legal disclaimer links", () => {
    render(
      <SiteShell activeNav="movies">
        <p>Body content</p>
      </SiteShell>
    );

    expect(screen.getByText("ScreenScout")).toBeInTheDocument();
    expect(screen.getByText("Skip to main content")).toHaveAttribute(
      "href",
      "#main-content"
    );
    expect(screen.getByRole("link", { name: "Data sources" })).toHaveAttribute(
      "href",
      "/data-sources"
    );
    expect(screen.getByRole("link", { name: "Privacy" })).toHaveAttribute(
      "href",
      "/privacy"
    );
    expect(screen.getByRole("link", { name: "Terms" })).toHaveAttribute(
      "href",
      "/terms"
    );
  });
});
