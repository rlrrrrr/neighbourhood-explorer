import * as z from "zod";
import { ApiRequestError } from "../metrics/api-json";
import { problemDetailsSchema } from "../metrics/metric-api-schema";
import {
  aiJobResponseSchema,
  chatTurnAcceptedSchema,
  type AiJobResponse,
  type ChatTurnAcceptedResponse,
  type ChatTurnRequest,
} from "./chat-api-schema";
import type { ChatSuggestionKey } from "./chat-suggestions";
import type { JudgmentLocale } from "./chat-locale";

const API_BASE_URL = import.meta.env.VITE_API_URL ?? "";

const conflictSchema = z.object({
  jobId: z.string().min(1),
});

async function problemFrom(response: Response) {
  try {
    const parsed = problemDetailsSchema.safeParse(await response.json());

    return parsed.success ? parsed.data : null;
  } catch {
    return null;
  }
}

export async function startChatTurn({
  sessionId,
  cityId,
  text,
  locale,
  clientRequestId,
  suggestionKey,
  signal,
}: {
  sessionId: string;
  cityId: number;
  text: string;
  locale: JudgmentLocale;
  clientRequestId: string;
  suggestionKey?: ChatSuggestionKey | null;
  signal: AbortSignal;
}): Promise<ChatTurnAcceptedResponse> {
  const body: ChatTurnRequest = {
    sessionId,
    text,
    locale,
    mapContext: { cityId },
    clientRequestId,
  };

  if (suggestionKey) {
    body.suggestionKey = suggestionKey;
  }

  const response = await fetch(`${API_BASE_URL}/api/v1/chat/turn`, {
    method: "POST",
    signal,
    headers: { Accept: "application/json", "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });

  if (response.status === 409) {
    const payload = await response.json().catch(() => null);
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

  if (!response.ok) {
    const problem = await problemFrom(response);

    throw new ApiRequestError({
      code: problem?.code ?? `http_${response.status}`,
      message: problem?.detail ?? `L'API a répondu ${response.status}.`,
    });
  }

  const payload = await response.json().catch(() => null);

  const parsed = chatTurnAcceptedSchema.safeParse(payload);

  if (!parsed.success) {
    throw new ApiRequestError({
      code: "invalid_response",
      message: "La réponse de /api/v1/chat/turn est invalide.",
    });
  }

  return parsed.data;
}

export async function readChatJob({
  jobId,
  signal,
}: {
  jobId: string;
  signal: AbortSignal;
}): Promise<AiJobResponse> {
  const response = await fetch(`${API_BASE_URL}/api/v1/ai/jobs/${encodeURIComponent(jobId)}`, {
    signal,
    headers: { Accept: "application/json" },
  });

  if (!response.ok) {
    const problem = await problemFrom(response);

    throw new ApiRequestError({
      code: problem?.code ?? `http_${response.status}`,
      message: problem?.detail ?? `L'API a répondu ${response.status}.`,
    });
  }

  const payload = await response.json().catch(() => null);

  const parsed = aiJobResponseSchema.safeParse(payload);

  if (!parsed.success) {
    throw new ApiRequestError({
      code: "invalid_response",
      message: `La réponse de /api/v1/ai/jobs/${jobId} est invalide.`,
    });
  }

  return parsed.data;
}

export async function cancelChatJob({
  jobId,
  signal,
}: {
  jobId: string;
  signal: AbortSignal;
}): Promise<void> {
  const response = await fetch(`${API_BASE_URL}/api/v1/ai/jobs/${encodeURIComponent(jobId)}`, {
    method: "DELETE",
    signal,
    headers: { Accept: "application/json" },
  });

  if (!response.ok) {
    const problem = await problemFrom(response);

    throw new ApiRequestError({
      code: problem?.code ?? `http_${response.status}`,
      message: problem?.detail ?? `L'API a répondu ${response.status}.`,
    });
  }
}
