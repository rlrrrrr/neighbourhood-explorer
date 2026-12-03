import { describe, expect, it } from "vite-plus/test";
import { aiJobResponseSchema, chatTurnResultSchema } from "./chat-api-schema";

const result = {
  matches: [
    {
      neighborhoodId: 1,
      name: "Caferağa Mahallesi",
      districtName: "Kadıköy",
      matchPercent: 82,
      isPartial: false,
      reasons: [{ metricKey: "cafes_density", effect: "positive" }],
      limits: [{ metricKey: "nightlife", effect: "negative" }],
    },
  ],
  reference: {
    neighborhoodId: 1,
    name: "Caferağa Mahallesi",
    districtName: "Kadıköy",
    profile: "own",
  },
  coverage: {
    approximated: ["greenery"],
    uncertain: [{ metricKey: "nightlife" }],
    conflicts: ["population_density"],
    notCovered: ["price"],
  },
  actions: [
    {
      type: "ask",
      code: "direction_uncertain",
      options: [],
      metricKeys: ["nightlife"],
    },
  ],
  methodVersion: "preferences-v3",
};

describe("chat API schema", () => {
  it("accepts a complete turn result", () => {
    expect(chatTurnResultSchema.parse(result)).toEqual(result);
  });

  it("accepts a job with a null result and a null stage", () => {
    const parsed = aiJobResponseSchema.parse({
      jobId: "abc",
      status: "queued",
      stage: null,
      result: null,
      error: null,
    });

    expect(parsed.status).toBe("queued");
  });

  it("accepts a failed job with its stable error code", () => {
    const parsed = aiJobResponseSchema.parse({
      jobId: "abc",
      status: "failed",
      stage: null,
      result: null,
      error: { code: "ai_timeout", detail: "Trop long." },
    });

    expect(parsed.error?.code).toBe("ai_timeout");
  });

  it("rejects an unknown reason effect", () => {
    const invalid = {
      ...result,
      matches: [
        {
          ...result.matches[0],
          reasons: [{ metricKey: "cafes_density", effect: "neutral" }],
        },
      ],
    };

    expect(chatTurnResultSchema.safeParse(invalid).success).toBe(false);
  });

  it("rejects a match percentage outside 0-100", () => {
    const invalid = {
      ...result,
      matches: [{ ...result.matches[0], matchPercent: 120 }],
    };

    expect(chatTurnResultSchema.safeParse(invalid).success).toBe(false);
  });
});
