import * as z from "zod";
import { ApiRequestError, ensureOk, fetchApi, parseApiJson } from "../metrics/api-json";
import { problemDetailsSchema } from "../metrics/metric-api-schema";
import {
  aiJobResponseSchema,
  chatTurnAcceptedSchema,
  type AiJobResponse,
  type ChatTurnAcceptedResponse,
  type ChatTurnRequest,
} from "./chat-api-schema";
import type { JudgmentLocale } from "./chat-locale";

const conflictSchema = z.object({
  jobId: z.string().min(1),
});

export async function startChatTurn({
  sessionId,
  cityId,
  text,
  locale,
  clientRequestId,
  signal,
}: {
  sessionId: string;
  cityId: number;
  text: string;
  locale: JudgmentLocale;
  clientRequestId: string;
  signal: AbortSignal;
}): Promise<ChatTurnAcceptedResponse> {
  const body: ChatTurnRequest = {
    sessionId,
    text,
    locale,
    mapContext: { cityId },
    clientRequestId,
  };

  const response = await fetchApi({
    path: "/api/v1/chat/turn",
    method: "POST",
    body,
    signal,
  });

  if (response.status === 409) {
    const payload: unknown = await response.json().catch(() => null);
    const conflict = conflictSchema.safeParse(payload);

    if (conflict.success) {
      return { jobId: conflict.data.jobId, status: "running", queuePosition: 0 };
    }

    const problem = problemDetailsSchema.safeParse(payload);

    throw new ApiRequestError({
      code: problem.success ? (problem.data.code ?? "job_already_running") : "job_already_running",
      message: problem.success
        ? (problem.data.detail ?? "Une analyse est déjà en cours.")
        : "Une analyse est déjà en cours.",
    });
  }

  if (response.ok && response.status === 200) {
    const payload: unknown = await response.json().catch(() => null);
    const parsed = aiJobResponseSchema.safeParse(payload);

    if (parsed.success) {
      return { jobId: parsed.data.jobId, status: "running", queuePosition: 0 };
    }
  }

  return parseApiJson({
    response,
    schema: chatTurnAcceptedSchema,
    path: "/api/v1/chat/turn",
  });
}

export async function readChatJob({
  jobId,
  signal,
}: {
  jobId: string;
  signal: AbortSignal;
}): Promise<AiJobResponse> {
  const path = `/api/v1/ai/jobs/${encodeURIComponent(jobId)}`;
  const response = await fetchApi({ path, signal });

  return parseApiJson({ response, schema: aiJobResponseSchema, path });
}

export async function cancelChatJob({
  jobId,
  signal,
}: {
  jobId: string;
  signal: AbortSignal;
}): Promise<void> {
  const response = await fetchApi({
    path: `/api/v1/ai/jobs/${encodeURIComponent(jobId)}`,
    method: "DELETE",
    signal,
  });

  await ensureOk(response);
}
