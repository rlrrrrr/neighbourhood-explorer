import { describe, expect, it } from "vite-plus/test";
import { readCurrentTheme, readStoredTheme, readSystemTheme, resolveTheme } from "./theme";

describe("theme", () => {
  it("falls back to the light theme when no browser is available", () => {
    expect(readStoredTheme()).toBeNull();
    expect(readSystemTheme()).toBe("light");
    expect(resolveTheme()).toBe("light");
    expect(readCurrentTheme()).toBe("light");
  });
});
