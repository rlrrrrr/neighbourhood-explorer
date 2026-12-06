import { describe, expect, it } from "vite-plus/test";
import { readCurrentTheme, readStoredTheme } from "./theme";

describe("theme", () => {
  it("falls back to the light theme when no browser is available", () => {
    expect(readStoredTheme()).toBe("light");
    expect(readCurrentTheme()).toBe("light");
  });
});
