import type { AiJobResponse, ChatTurnResult } from "./chat-api-schema";

export type ChatJobOutcome =
  | { status: "waiting" }
  | { status: "ready"; result: ChatTurnResult }
  | { status: "cancelled" }
  | { status: "error"; code: string; detail: string | null };

export function chatJobOutcome(job: AiJobResponse): ChatJobOutcome {
  if (job.status === "queued" || job.status === "running") {
    return { status: "waiting" };
  }

  if (job.status === "succeeded") {
    return job.result
      ? { status: "ready", result: job.result }
      : { status: "error", code: "invalid_response", detail: null };
  }

  if (job.status === "cancelled") {
    return { status: "cancelled" };
  }

  return {
    status: "error",
    code: job.error?.code ?? "unexpected_error",
    detail: job.error?.detail ?? null,
  };
}
