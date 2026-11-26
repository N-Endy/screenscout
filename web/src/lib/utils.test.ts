import { describe, expect, it } from "vitest";
import { formatNaira } from "./utils";

describe("formatNaira", () => {
  it("formats integer kobo into Naira without decimals", () => {
    expect(formatNaira(650000)).toBe("₦6,500");
    expect(formatNaira(1000000)).toBe("₦10,000");
  });

  it("never guesses or displays ₦0 when price is null or undefined", () => {
    expect(formatNaira(null)).toBe("Price on cinema site");
    expect(formatNaira(undefined)).toBe("Price on cinema site");
  });
});
