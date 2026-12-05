import { useCallback, useEffect, useRef, useState, type ReactNode } from "react";
import { useLocaleContext } from "fbtee";
import { ApiRequestError } from "../metrics/api-json";
import { useCity } from "../metrics/use-city";
import { cancelChatJob, readChatJob, startChatTurn } from "./chat-client";
import type { ChatJobOutcome } from "./chat-job-outcome";
import { chatJobOutcome } from "./chat-job-outcome";
import { judgmentLocale } from "./chat-locale";
import type { ChatSuggestionKey } from "./chat-suggestions";
import {
  ChatTurnContext,
  type ChatSubmitInput,
  type ChatTurnContextValue,
  type ChatTurnState,
} from "./use-chat-turn";

const POLL_INTERVAL_MS = 2000;

const JOB_DEADLINE_MS = 260_000;

const SESSION_STORAGE_KEY = "chat:session-id";
const JOB_STORAGE_KEY = "chat:job-id";
const MESSAGE_STORAGE_KEY = "chat:last-message";

function delay(milliseconds: number): Promise<void> {
  return new Promise((resolve) => {
    setTimeout(resolve, milliseconds);
  });
}

function readStored(key: string): string | null {
  if (typeof window === "undefined") {
    return null;
  }

  try {
    return window.sessionStorage.getItem(key);
  } catch {
    return null;
  }
}

function writeStored(key: string, value: string): void {
  if (typeof window === "undefined") {
    return;
  }

  try {
    window.sessionStorage.setItem(key, value);
  } catch {
    return;
  }
}

function removeStored(key: string): void {
  if (typeof window === "undefined") {
    return;
  }

  try {
    window.sessionStorage.removeItem(key);
  } catch {
    return;
  }
}

function sessionId(): string {
  const stored = readStored(SESSION_STORAGE_KEY);

  if (stored !== null) {
    return stored;
  }

  const created = crypto.randomUUID();
  writeStored(SESSION_STORAGE_KEY, created);

  return created;
}

export function ChatTurnProvider({ children }: { children: ReactNode }) {
  const { locale } = useLocaleContext();
  const { state: city } = useCity();
  const cityId = city.status === "ready" ? city.city.plateCode : null;

  const initialJobId = readStored(JOB_STORAGE_KEY);

  const [state, setState] = useState<ChatTurnState>(() =>
    initialJobId === null
      ? { status: "idle" }
      : { status: "running", jobId: initialJobId, stage: null },
  );

  const [lastMessage, setLastMessage] = useState(() => readStored(MESSAGE_STORAGE_KEY) ?? "");
  const [hasUnseenResult, setHasUnseenResult] = useState(false);
  const jobIdRef = useRef<string | null>(initialJobId);
  const abortRef = useRef<AbortController | null>(null);
  const generationRef = useRef(0);
  const lastSuggestionKeyRef = useRef<ChatSuggestionKey | undefined>(undefined);

  const forgetJob = useCallback((jobId: string) => {
    void cancelChatJob({ jobId, signal: new AbortController().signal }).catch(() => {});
  }, []);

  const finish = useCallback((generation: number, outcome: ChatJobOutcome) => {
    if (generation !== generationRef.current) {
      return;
    }

    jobIdRef.current = null;
    removeStored(JOB_STORAGE_KEY);

    if (outcome.status === "ready") {
      setState({ status: "ready", result: outcome.result });
      setHasUnseenResult(true);

      return;
    }

    if (outcome.status === "error") {
      setState({ status: "error", code: outcome.code, detail: outcome.detail });

      return;
    }

    setState({ status: "idle" });
  }, []);

  const trackJob = useCallback(
    async (jobId: string, generation: number, signal: AbortSignal) => {
      const deadline = Date.now() + JOB_DEADLINE_MS;

      while (true) {
        if (Date.now() > deadline) {
          finish(generation, {
            status: "error",
            code: "ai_timeout",
            detail: null,
          });

          return;
        }

        await delay(POLL_INTERVAL_MS);

        if (generation !== generationRef.current) {
          return;
        }

        let job;

        try {
          job = await readChatJob({ jobId, signal });
        } catch (error) {
          if (generation !== generationRef.current) {
            return;
          }

          if (error instanceof DOMException && error.name === "AbortError") {
            return;
          }

          jobIdRef.current = null;
          removeStored(JOB_STORAGE_KEY);
          setState({
            status: "error",
            code: error instanceof ApiRequestError ? error.code : "network_error",
            detail: null,
          });

          return;
        }

        if (generation !== generationRef.current) {
          return;
        }

        const outcome = chatJobOutcome(job);

        if (outcome.status === "waiting") {
          setState({ status: "running", jobId, stage: job.stage ?? null });
          continue;
        }

        finish(generation, outcome);

        return;
      }
    },
    [finish],
  );

  const submit = useCallback(
    ({ text, suggestionKey }: ChatSubmitInput) => {
      const trimmed = text.trim();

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
      lastSuggestionKeyRef.current = suggestionKey;
      setLastMessage(trimmed);
      writeStored(MESSAGE_STORAGE_KEY, trimmed);
      setHasUnseenResult(false);
      setState({ status: "starting" });

      void (async () => {
        try {
          const accepted = await startChatTurn({
            sessionId: sessionId(),
            cityId,
            text: trimmed,
            locale: judgmentLocale(locale),
            clientRequestId: crypto.randomUUID(),
            suggestionKey,
            signal: controller.signal,
          });

          if (generation !== generationRef.current) {
            forgetJob(accepted.jobId);

            return;
          }

          jobIdRef.current = accepted.jobId;
          writeStored(JOB_STORAGE_KEY, accepted.jobId);
          setState({ status: "running", jobId: accepted.jobId, stage: null });
          await trackJob(accepted.jobId, generation, controller.signal);
        } catch (error) {
          if (generation !== generationRef.current) {
            return;
          }

          if (error instanceof DOMException && error.name === "AbortError") {
            return;
          }

          setState({
            status: "error",
            code: error instanceof ApiRequestError ? error.code : "network_error",
            detail: null,
          });
        }
      })();
    },
    [cityId, forgetJob, locale, trackJob],
  );

  const cancel = useCallback(() => {
    generationRef.current += 1;
    abortRef.current?.abort();

    if (jobIdRef.current !== null) {
      forgetJob(jobIdRef.current);
      jobIdRef.current = null;
    }

    removeStored(JOB_STORAGE_KEY);
    setState({ status: "idle" });
  }, [forgetJob]);

  const retry = useCallback(() => {
    if (lastMessage.length > 0) {
      submit({ text: lastMessage, suggestionKey: lastSuggestionKeyRef.current });
    }
  }, [lastMessage, submit]);

  const markResultSeen = useCallback(() => {
    setHasUnseenResult(false);
  }, []);

  useEffect(() => {
    if (jobIdRef.current === null) {
      return;
    }

    const jobId = jobIdRef.current;
    const generation = generationRef.current + 1;
    generationRef.current = generation;
    const controller = new AbortController();
    abortRef.current = controller;

    void trackJob(jobId, generation, controller.signal);
  }, [trackJob]);

  useEffect(() => {
    return () => {
      generationRef.current += 1;
      abortRef.current?.abort();
    };
  }, []);

  const value: ChatTurnContextValue = {
    state,
    lastMessage,
    hasUnseenResult,
    submit,
    cancel,
    retry,
    markResultSeen,
  };

  return <ChatTurnContext.Provider value={value}>{children}</ChatTurnContext.Provider>;
}
