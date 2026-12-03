import { describe, expect, it } from "vite-plus/test";
import { cancelChatJob, readChatJob, startChatTurn } from "./chat-client";

function jsonResponse(payload: unknown, status = 200): Response {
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

describe("chat client", () => {
  it("posts the message and city, then reads the accepted job", async () => {
    let capturedUrl = "";
    let capturedInit: RequestInit | undefined;
    let capturedBody: unknown;

    await withFetch(
      (input, init) => {
        capturedUrl = requestUrl(input);
        capturedInit = init;
        capturedBody = init?.body;

        return Promise.resolve(jsonResponse({ jobId: "job-1", status: "queued" }, 202));
      },
      async () => {
        const accepted = await startChatTurn({
          cityId: 34,
          message: "Un quartier calme",
          locale: "fr",
          signal: new AbortController().signal,
        });

        expect(accepted).toEqual({ jobId: "job-1", status: "queued" });
      },
    );

    expect(capturedUrl).toContain("/api/v1/chat/turn");
    expect(capturedInit?.method).toBe("POST");
    expect(capturedBody).toBe(
      JSON.stringify({ cityId: 34, message: "Un quartier calme", locale: "fr" }),
    );
  });

  it("reads a running job without a result", async () => {
    await withFetch(
      () =>
        Promise.resolve(
          jsonResponse({
            jobId: "job-1",
            status: "running",
            stage: "directions",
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
        expect(job.stage).toBe("directions");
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
              status: 429,
              code: "ai_busy",
              detail: "Réessaie dans un instant.",
            },
            429,
          ),
        ),
      async () => {
        await expect(
          startChatTurn({
            cityId: 34,
            message: "Un quartier calme",
            locale: "fr",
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
            cityId: 34,
            message: "Un quartier calme",
            locale: "fr",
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
