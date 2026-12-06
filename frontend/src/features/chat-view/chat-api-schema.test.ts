import { describe, expect, it } from "vite-plus/test";
import { aiJobResponseSchema, chatTurnResultSchema } from "./chat-api-schema";

const result = {
  message: "J'ai compris : le calme.",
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
    level: "neighborhood",
    profile: "own",
  },
  coverage: {
    approximated: ["calm"],
    uncertain: [{ metricKey: "nightlife" }],
    conflicts: ["population_density"],
    notCovered: [{ topic: "price" }],
  },
  actions: [
    {
      type: "ask",
      code: "direction_uncertain",
      options: [],
      metricKeys: ["nightlife"],
    },
  ],
  methodVersion: "preferences-v4",
};

describe("chat API schema", () => {
  it("accepts a complete turn result", () => {
    expect(chatTurnResultSchema.parse(result)).toEqual(result);
  });

  it("accepts a district reference", () => {
    const parsed = chatTurnResultSchema.parse({
      ...result,
      reference: {
        name: "Kadıköy",
        districtName: null,
        level: "district",
        profile: "district_weighted_mean",
      },
    });

    expect(parsed.reference?.level).toBe("district");
  });

  it("accepts a job with a null result and a null stage", () => {
    const parsed = aiJobResponseSchema.parse({
      jobId: "abc",
      status: "queued",
      stage: null,
      queuePosition: 1,
      result: null,
      error: null,
    });

    expect(parsed.status).toBe("queued");
  });

  it("accepts a finished job with its result", () => {
    const parsed = aiJobResponseSchema.parse({
      jobId: "abc",
      status: "done",
      stage: "matching",
      queuePosition: 0,
      result,
      error: null,
    });

    expect(parsed.status).toBe("done");
    expect(parsed.result?.message).toBe(result.message);
  });

  it("accepts a failed job with its stable error code", () => {
    const parsed = aiJobResponseSchema.parse({
      jobId: "abc",
      status: "failed",
      stage: null,
      queuePosition: 0,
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

  it("ignores an action type that the contract does not define", () => {
    const invalid = {
      ...result,
      actions: [{ type: "notice", code: "unsupported_price", options: [], metricKeys: [] }],
    };

    const parsed = chatTurnResultSchema.safeParse(invalid);

    expect(parsed.success).toBe(true);
    expect(parsed.data?.actions).toEqual([]);
  });
});
