import { describe, expect, it } from "vite-plus/test";
import type { AiJobResponse } from "./chat-api-schema";
import { chatJobOutcome } from "./chat-job-outcome";

const result = {
  message: "J'ai compris : le calme.",
  matches: [],
  reference: null,
  coverage: { approximated: [], uncertain: [], conflicts: [], notCovered: [] },
  actions: [],
  methodVersion: "preferences-v4",
};

function job(overrides: Partial<AiJobResponse>): AiJobResponse {
  return {
    jobId: "job-1",
    status: "queued",
    stage: null,
    queuePosition: 0,
    result: null,
    error: null,
    ...overrides,
  };
}

describe("chat job outcome", () => {
  it("keeps waiting while the job is queued or running", () => {
    expect(chatJobOutcome(job({ status: "queued" })).status).toBe("waiting");
    expect(chatJobOutcome(job({ status: "running", stage: "wish" })).status).toBe("waiting");
  });

  it("returns the result once the job is done", () => {
    const outcome = chatJobOutcome(job({ status: "done", result }));

    expect(outcome).toEqual({ status: "ready", result });
  });

  it("reports a done job without a result as an invalid response", () => {
    expect(chatJobOutcome(job({ status: "done", result: null }))).toEqual({
      status: "error",
      code: "invalid_response",
      detail: null,
    });
  });

  it("carries the stable error code of a failed job", () => {
    expect(
      chatJobOutcome(
        job({
          status: "failed",
          error: { code: "not_a_neighborhood_request", detail: "Hors sujet." },
        }),
      ),
    ).toEqual({
      status: "error",
      code: "not_a_neighborhood_request",
      detail: "Hors sujet.",
    });
  });

  it("reports a cancelled job without an error", () => {
    expect(chatJobOutcome(job({ status: "cancelled" }))).toEqual({ status: "cancelled" });
  });
});
