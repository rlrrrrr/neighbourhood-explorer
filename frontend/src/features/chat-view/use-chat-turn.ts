import { createContext, useContext } from "react";
import type { ChatTurnResult } from "./chat-api-schema";
import type { ChatSuggestionKey } from "./chat-suggestions";

export type ChatTurnState =
  | { status: "idle" }
  | { status: "starting" }
  | { status: "running"; jobId: string; stage: string | null }
  | { status: "ready"; result: ChatTurnResult }
  | { status: "error"; code: string; detail: string | null };

export type ChatSubmitInput = {
  text: string;
  suggestionKey?: ChatSuggestionKey;
};

export type ChatTurnContextValue = {
  state: ChatTurnState;
  lastMessage: string;
  hasUnseenResult: boolean;
  submit: (input: ChatSubmitInput) => void;
  cancel: () => void;
  retry: () => void;
  markResultSeen: () => void;
};

export const ChatTurnContext = createContext<ChatTurnContextValue | null>(null);

export function useChatTurn(): ChatTurnContextValue {
  const context = useContext(ChatTurnContext);

  if (context === null) {
    throw new Error("useChatTurn must be used inside ChatTurnProvider");
  }

  return context;
}
