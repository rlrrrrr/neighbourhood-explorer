import { describe, expect, it } from "vite-plus/test";
import { judgmentLocale } from "./chat-locale";

describe("judgment locale", () => {
  it("keeps the languages the judgment model supports", () => {
    expect(judgmentLocale("fr")).toBe("fr");
    expect(judgmentLocale("en")).toBe("en");
    expect(judgmentLocale("tr")).toBe("tr");
  });

  it("falls back to English for Arabic and to French for anything else", () => {
    expect(judgmentLocale("ar")).toBe("en");
    expect(judgmentLocale("de")).toBe("fr");
  });
});
