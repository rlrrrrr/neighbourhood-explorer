import * as z from "zod";
import { problemDetailsSchema, type ProblemDetails } from "./metric-api-schema";

const API_BASE_URL = import.meta.env.VITE_API_URL ?? "";

export class ApiRequestError extends Error {
  readonly code: string;

  constructor({ code, message }: { code: string; message: string }) {
    super(message);
    this.name = "ApiRequestError";
    this.code = code;
  }
}

export async function fetchApi({
  path,
  signal,
  method = "GET",
  body,
  accept = "application/json, application/geo+json",
}: {
  path: string;
  signal: AbortSignal;
  method?: string;
  body?: unknown;
  accept?: string;
}): Promise<Response> {
  const headers: { Accept: string; "Content-Type"?: string } = { Accept: accept };

  if (body !== undefined) {
    headers["Content-Type"] = "application/json";
  }

  return fetch(`${API_BASE_URL}${path}`, {
    method,
    signal,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });
}

export async function parseApiJson<Output>({
  response,
  schema,
  path,
}: {
  response: Response;
  schema: z.ZodType<Output>;
  path: string;
}): Promise<Output> {
  if (!response.ok) {
    throw await apiErrorFrom(response);
  }

  const payload: unknown = await response.json();
  const parsed = schema.safeParse(payload);

  if (!parsed.success) {
    throw new ApiRequestError({
      code: "invalid_response",
      message: `La réponse de ${path} est invalide.`,
    });
  }

  return parsed.data;
}

export async function ensureOk(response: Response): Promise<void> {
  if (!response.ok) {
    throw await apiErrorFrom(response);
  }
}

export async function getApiJson<Output>({
  path,
  schema,
  signal,
}: {
  path: string;
  schema: z.ZodType<Output>;
  signal: AbortSignal;
}): Promise<Output> {
  const response = await fetchApi({ path, signal });

  return parseApiJson({ response, schema, path });
}

export async function readProblemDetails(response: Response): Promise<ProblemDetails | null> {
  try {
    const payload: unknown = await response.json();
    const parsed = problemDetailsSchema.safeParse(payload);

    return parsed.success ? parsed.data : null;
  } catch {
    return null;
  }
}

export async function apiErrorFrom(response: Response): Promise<ApiRequestError> {
  const problem = await readProblemDetails(response);

  return new ApiRequestError({
    code: problem?.code ?? `http_${response.status}`,
    message: problem?.detail ?? `L'API a répondu ${response.status}.`,
  });
}
