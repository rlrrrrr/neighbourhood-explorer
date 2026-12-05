import { fbt, type TranslatedString } from "fbtee";

export type ChatSuggestionKey = "calm" | "cafes" | "metro";

export type ChatSuggestion = {
  key: ChatSuggestionKey;
  label: () => TranslatedString;
  message: () => TranslatedString;
};

export const CHAT_SUGGESTIONS: readonly ChatSuggestion[] = [
  {
    key: "calm",
    label: () => fbt("Calme", "Chat suggestion label: a calm neighborhood"),
    message: () =>
      fbt(
        "Un quartier calme avec de la verdure et des cafés",
        "Chat suggestion message sent when the visitor clicks Calme",
      ),
  },
  {
    key: "cafes",
    label: () => fbt("Cafés", "Chat suggestion label: cafés and restaurants"),
    message: () =>
      fbt(
        "Un quartier animé avec beaucoup de cafés et de restaurants",
        "Chat suggestion message sent when the visitor clicks Cafés",
      ),
  },
  {
    key: "metro",
    label: () => fbt("Métro proche", "Chat suggestion label: close to public transport"),
    message: () =>
      fbt(
        "Un quartier bien desservi par les transports, près du métro",
        "Chat suggestion message sent when the visitor clicks Métro proche",
      ),
  },
];
