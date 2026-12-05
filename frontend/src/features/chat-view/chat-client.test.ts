import * as z from "zod";
import { describe, expect, it } from "vite-plus/test";
import { cancelChatJob, readChatJob, startChatTurn } from "./chat-client";

const requestBodySchema = z.object({
  sessionId: z.string(),
  text: z.string(),
  locale: z.string(),
  mapContext: z.object({ cityId: z.number() }),
  clientRequestId: z.string(),
  suggestionKey: z.string().optional(),
});

type JsonPayload =
  | { jobId: string; status: "queued" | "running"; queuePosition: number }
  | {
      jobId: string;
      status: "running";
      stage: string;
      queuePosition: number;
      result: null;
      error: null;
    }
  | { title: string; status: number; code: string; detail: string; jobId?: string }
  | { jobId: string };

function jsonResponse(payload: JsonPayload, status = 200): Response {
  return new Response(JSON.stringify(payload), {
    status,
    headers: { "content-type": "application/json" },
  });
}

async function withFetch(
  fetchReplacement: (input: RequestInfo | URL, init?: RequestInit) => Promise<Response>,
  run: () => Promise<void>,
): Promise<void> {
  const originalFetch = globalThis.fetch;
  globalThis.fetch = async (input, init) => fetchReplacement(input, init);

  try {
    await run();
  } finally {
    globalThis.fetch = originalFetch;
  }
}

function requestUrl(input: RequestInfo | URL): string {
  if (input instanceof URL) {
    return input.toString();
  }

  if (input instanceof Request) {
    return input.url;
  }

  return input;
}

function requestBody(init: RequestInit | undefined) {
  return requestBodySchema.parse(JSON.parse(z.string().parse(init?.body)));
}

describe("chat client", () => {
  it("posts the message, session and map context, then reads the accepted job", async () => {
    let capturedUrl = "";
    let capturedInit: RequestInit | undefined;

    await withFetch(
      (input, init) => {
        capturedUrl = requestUrl(input);
        capturedInit = init;

        return Promise.resolve(
          jsonResponse({ jobId: "job-1", status: "queued", queuePosition: 0 }, 202),
        );
      },
      async () => {
        const accepted = await startChatTurn({
          sessionId: "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
          cityId: 34,
          text: "Un quartier calme",
          locale: "fr",
          clientRequestId: "turn-1",
          signal: new AbortController().signal,
        });

        expect(accepted).toEqual({ jobId: "job-1", status: "queued", queuePosition: 0 });
      },
    );

    expect(capturedUrl).toContain("/api/v1/chat/turn");
    expect(capturedInit?.method).toBe("POST");
    expect(requestBody(capturedInit)).toEqual({
      sessionId: "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
      text: "Un quartier calme",
      locale: "fr",
      mapContext: { cityId: 34 },
      clientRequestId: "turn-1",
    });
  });

  it("sends the predefined suggestion key", async () => {
    let capturedInit: RequestInit | undefined;

    await withFetch(
      (_input, init) => {
        capturedInit = init;

        return Promise.resolve(
          jsonResponse({ jobId: "job-2", status: "queued", queuePosition: 0 }, 202),
        );
      },
      async () => {
        await startChatTurn({
          sessionId: "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
          cityId: 34,
          text: "Un quartier calme",
          locale: "fr",
          clientRequestId: "turn-2",
          suggestionKey: "calm",
          signal: new AbortController().signal,
        });
      },
    );

    expect(requestBody(capturedInit)).toMatchObject({ suggestionKey: "calm" });
  });

  it("resumes the active job when one is already running", async () => {
    await withFetch(
      () =>
        Promise.resolve(
          jsonResponse(
            {
              title: "Conflit",
              status: 409,
              code: "job_already_running",
              detail: "Une analyse est déjà en cours.",
              jobId: "job-active",
            },
            409,
          ),
        ),
      async () => {
        const accepted = await startChatTurn({
          sessionId: "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
          cityId: 34,
          text: "Un quartier calme",
          locale: "fr",
          clientRequestId: "turn-3",
          signal: new AbortController().signal,
        });

        expect(accepted).toEqual({ jobId: "job-active", status: "running", queuePosition: 0 });
      },
    );
  });

  it("reads a running job with its stage and queue position", async () => {
    await withFetch(
      () =>
        Promise.resolve(
          jsonResponse({
            jobId: "job-1",
            status: "running",
            stage: "understanding",
            queuePosition: 0,
            result: null,
            error: null,
          }),
        ),
      async () => {
        const job = await readChatJob({
          jobId: "job-1",
          signal: new AbortController().signal,
        });

        expect(job.status).toBe("running");
        expect(job.stage).toBe("understanding");
      },
    );
  });

  it("turns a problem response into an ApiRequestError with its stable code", async () => {
    await withFetch(
      () =>
        Promise.resolve(
          jsonResponse(
            {
              title: "Trop de demandes",
              status: 503,
              code: "ai_busy",
              detail: "Réessaie dans un instant.",
            },
            503,
          ),
        ),
      async () => {
        await expect(
          startChatTurn({
            sessionId: "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
            cityId: 34,
            text: "Un quartier calme",
            locale: "fr",
            clientRequestId: "turn-4",
            signal: new AbortController().signal,
          }),
        ).rejects.toMatchObject({ code: "ai_busy" });
      },
    );
  });

  it("rejects a response that does not match the contract", async () => {
    await withFetch(
      () => Promise.resolve(jsonResponse({ jobId: "job-1" }, 202)),
      async () => {
        await expect(
          startChatTurn({
            sessionId: "3f2504e0-4f89-11d3-9a0c-0305e82c3301",
            cityId: 34,
            text: "Un quartier calme",
            locale: "fr",
            clientRequestId: "turn-5",
            signal: new AbortController().signal,
          }),
        ).rejects.toMatchObject({ code: "invalid_response" });
      },
    );
  });

  it("cancels a job with a DELETE that returns no content", async () => {
    let capturedMethod = "";

    await withFetch(
      (_input, init) => {
        capturedMethod = init?.method ?? "";

        return Promise.resolve(new Response(null, { status: 204 }));
      },
      async () => {
        await cancelChatJob({
          jobId: "job-1",
          signal: new AbortController().signal,
        });
      },
    );

    expect(capturedMethod).toBe("DELETE");
  });
});
