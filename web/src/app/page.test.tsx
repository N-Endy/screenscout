import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import HomePage from "./page";

describe("HomePage", () => {
  it("renders the Lagos Cinema Ticket Finder heading and corridors", () => {
    render(<HomePage />);
    expect(screen.getByText("DoomsDay")).toBeInTheDocument();
    expect(screen.getByText("Victoria Island & Ikoyi")).toBeInTheDocument();
    expect(screen.getByText("Lekki & Ajah")).toBeInTheDocument();
  });
});
