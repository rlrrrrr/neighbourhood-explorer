import * as z from "zod";
import { ApiRequestError } from "../metrics/api-json";
import { problemDetailsSchema } from "../metrics/metric-api-schema";
import {
  aiJobResponseSchema,
  chatTurnAcceptedSchema,
  type AiJobResponse,
  type ChatTurnAcceptedResponse,
} from "./chat-api-schema";

const API_BASE_URL = import.meta.env.VITE_API_URL ?? "";

async function readProblemDetails(response: Response) {
  try {
    const payload: unknown = await response.json();
    const parsed = problemDetailsSchema.safeParse(payload);

    return parsed.success ? parsed.data : null;
  } catch {
    return null;
  }
}

async function chatRequest<Output>({
  path,
  method,
  body,
  schema,
  signal,
}: {
  path: string;
  method: "GET" | "POST" | "DELETE";
  body?: unknown;
  schema: z.ZodType<Output>;
  signal: AbortSignal;
}): Promise<Output> {
  const headers: Record<string, string> = { Accept: "application/json" };

  if (body !== undefined) {
    headers["Content-Type"] = "application/json";
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    method,
    signal,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  if (!response.ok) {
    const problem = await readProblemDetails(response);
    throw new ApiRequestError({
      code: problem?.code ?? `http_${response.status}`,
      message: problem?.detail ?? `L'API a répondu ${response.status}.`,
    });
  }

  const payload: unknown = response.status === 204 ? null : await response.json();
  const parsed = schema.safeParse(payload);

  if (!parsed.success) {
    throw new ApiRequestError({
      code: "invalid_response",
      message: `La réponse de ${path} est invalide.`,
    });
  }

  return parsed.data;
}

export function startChatTurn({
  cityId,
  message,
  locale,
  signal,
}: {
  cityId: number;
  message: string;
  locale: "fr" | "en" | "tr";
  signal: AbortSignal;
}): Promise<ChatTurnAcceptedResponse> {
  return chatRequest({
    path: "/api/v1/chat/turn",
    method: "POST",
    body: { cityId, message, locale },
    schema: chatTurnAcceptedSchema,
    signal,
  });
}

export function readChatJob({
  jobId,
  signal,
}: {
  jobId: string;
  signal: AbortSignal;
}): Promise<AiJobResponse> {
  return chatRequest({
    path: `/api/v1/ai/jobs/${encodeURIComponent(jobId)}`,
    method: "GET",
    schema: aiJobResponseSchema,
    signal,
  });
}

export async function cancelChatJob({
  jobId,
  signal,
}: {
  jobId: string;
  signal: AbortSignal;
}): Promise<void> {
  await chatRequest({
    path: `/api/v1/ai/jobs/${encodeURIComponent(jobId)}`,
    method: "DELETE",
    schema: z.null(),
    signal,
  });
}
