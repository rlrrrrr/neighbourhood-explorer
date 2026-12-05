import { describe, expect, it } from "vite-plus/test";
import "../../app/locale-runtime";
import {
  chatErrorMessage,
  chatStageLabel,
  clarificationMessage,
  conceptLabel,
  isAiUnavailableCode,
  metricNameFor,
  unsupportedAspectLabel,
} from "./chat-copy";

describe("chat copy", () => {
  it("composes a clarification answer from the original message", () => {
    const message = clarificationMessage({
      original: "Un quartier calme",
      metricName: "la verdure",
      target: "high",
    });

    expect(message).toBe("Un quartier calme — plus de la verdure");
  });

  it("keeps a clarification answer within the API message limit", () => {
    const message = clarificationMessage({
      original: "a".repeat(500),
      metricName: "la verdure",
      target: "high",
    });

    expect(message.length).toBeLessThanOrEqual(500);
    expect(message).toContain("plus de la verdure");
  });

  it("explains an AI outage without hiding the other views", () => {
    const message = chatErrorMessage("ai_unavailable");

    expect(message).toContain("indisponible");
    expect(message).toContain("carte");
    expect(isAiUnavailableCode("ai_unavailable")).toBe(true);
    expect(isAiUnavailableCode("invalid_text")).toBe(false);
  });

  it("translates a job stage", () => {
    expect(chatStageLabel("matching")).toContain("classe");
    expect(chatStageLabel("understanding")).toContain("compte");
    expect(chatStageLabel(null)).toContain("analyse");
  });

  it("falls back to the raw metric key when no definition is loaded", () => {
    expect(metricNameFor("greenery", new Map())).toBe("greenery");
    expect(metricNameFor("greenery", new Map([["greenery", "la verdure"]]))).toBe("la verdure");
  });

  it("names the price as an uncovered aspect", () => {
    expect(unsupportedAspectLabel("price")).toContain("prix");
    expect(unsupportedAspectLabel("other")).toBe("other");
  });

  it("names an approximated concept in the interface language", () => {
    expect(conceptLabel("calm")).toContain("calme");
    expect(conceptLabel("everyday")).toContain("quotidien");
    expect(conceptLabel("unknown")).toBe("unknown");
  });
});
