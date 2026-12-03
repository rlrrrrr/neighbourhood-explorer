import { useCallback, useEffect, useRef, useState } from "react";
import { ApiRequestError } from "../metrics/api-json";
import type { ChatTurnResult } from "./chat-api-schema";
import { cancelChatJob, readChatJob, startChatTurn } from "./chat-client";
import type { ChatJobOutcome } from "./chat-job-outcome";
import { chatJobOutcome } from "./chat-job-outcome";
import type { JudgmentLocale } from "./chat-locale";

export type ChatTurnState =
  | { status: "idle" }
  | { status: "starting" }
  | { status: "running"; jobId: string; stage: string | null }
  | { status: "ready"; result: ChatTurnResult }
  | { status: "error"; code: string; detail: string | null };

const POLL_INTERVAL_MS = 700;

const JOB_DEADLINE_MS = 260_000;

function delay(milliseconds: number): Promise<void> {
  return new Promise((resolve) => {
    setTimeout(resolve, milliseconds);
  });
}

function isAbortError(error: unknown): boolean {
  return error instanceof DOMException && error.name === "AbortError";
}

export function useChatTurn({ cityId, locale }: { cityId: number | null; locale: JudgmentLocale }) {
  const [state, setState] = useState<ChatTurnState>({ status: "idle" });
  const [lastMessage, setLastMessage] = useState("");
  const jobIdRef = useRef<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);
  const generationRef = useRef(0);

  const forgetJob = useCallback((jobId: string) => {
    void cancelChatJob({ jobId, signal: new AbortController().signal }).catch(() => {});
  }, []);

  const submit = useCallback(
    async (message: string) => {
      const trimmed = message.trim();

      if (cityId === null || trimmed.length === 0) {
        return;
      }

      const generation = generationRef.current + 1;
      generationRef.current = generation;

      abortRef.current?.abort();

      if (jobIdRef.current !== null) {
        forgetJob(jobIdRef.current);
        jobIdRef.current = null;
      }

      const controller = new AbortController();
      abortRef.current = controller;
      setLastMessage(trimmed);
      setState({ status: "starting" });

      try {
        const accepted = await startChatTurn({
          cityId,
          message: trimmed,
          locale,
          signal: controller.signal,
        });

        if (generation !== generationRef.current) {
          forgetJob(accepted.jobId);

          return;
        }

        jobIdRef.current = accepted.jobId;
        setState({ status: "running", jobId: accepted.jobId, stage: null });

        const deadline = Date.now() + JOB_DEADLINE_MS;

        while (true) {
          if (Date.now() > deadline) {
            throw new ApiRequestError({
              code: "ai_timeout",
              message: "L'analyse a pris trop de temps.",
            });
          }

          await delay(POLL_INTERVAL_MS);

          if (generation !== generationRef.current) {
            return;
          }

          const job = await readChatJob({
            jobId: accepted.jobId,
            signal: controller.signal,
          });

          if (generation !== generationRef.current) {
            return;
          }

          const outcome: ChatJobOutcome = chatJobOutcome(job);

          if (outcome.status === "waiting") {
            setState({
              status: "running",
              jobId: accepted.jobId,
              stage: job.stage ?? null,
            });
            continue;
          }

          jobIdRef.current = null;

          if (outcome.status === "ready") {
            setState({ status: "ready", result: outcome.result });
          } else if (outcome.status === "error") {
            setState({ status: "error", code: outcome.code, detail: outcome.detail });
          } else {
            setState({ status: "idle" });
          }

          return;
        }
      } catch (error) {
        if (generation !== generationRef.current || isAbortError(error)) {
          return;
        }

        setState({
          status: "error",
          code: error instanceof ApiRequestError ? error.code : "network_error",
          detail: null,
        });
      }
    },
    [cityId, forgetJob, locale],
  );

  const cancel = useCallback(() => {
    generationRef.current += 1;
    abortRef.current?.abort();

    if (jobIdRef.current !== null) {
      forgetJob(jobIdRef.current);
      jobIdRef.current = null;
    }

    setState({ status: "idle" });
  }, [forgetJob]);

  useEffect(() => {
    return () => {
      generationRef.current += 1;
      abortRef.current?.abort();

      if (jobIdRef.current !== null) {
        forgetJob(jobIdRef.current);
        jobIdRef.current = null;
      }
    };
  }, [forgetJob]);

  const retry = useCallback(() => {
    if (lastMessage.length > 0) {
      void submit(lastMessage);
    }
  }, [lastMessage, submit]);

  return { state, lastMessage, submit, cancel, retry };
}
