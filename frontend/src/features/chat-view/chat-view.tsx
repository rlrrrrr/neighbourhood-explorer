import { useEffect } from "react";
import { useLocaleContext } from "fbtee";
import { localizedMetricName, localizedMetricSubject } from "../metrics/metric-presentation";
import { useCity } from "../metrics/use-city";
import { useMetricDefinitions } from "../metrics/use-metric-definitions";
import { ChatScreen } from "./chat-screen";
import { useChatTurn } from "./use-chat-turn";

interface ChatViewProps {
  onShowOnMap: (neighborhoodId: number) => void;
  onOpenMap: () => void;
}

export function ChatView({ onShowOnMap, onOpenMap }: ChatViewProps) {
  const { locale } = useLocaleContext();
  const { state: city, reload: reloadCity } = useCity();
  const { state: definitions, reload: reloadDefinitions } = useMetricDefinitions();
  const { state, lastMessage, submit, cancel, retry, markResultSeen } = useChatTurn();

  useEffect(() => {
    if (state.status === "ready") {
      markResultSeen();
    }
  }, [state.status, markResultSeen]);

  const metricNames = new Map(
    definitions.status === "ready"
      ? definitions.definitions.map(
          (definition) => [definition.key, localizedMetricName(definition, locale)] as const,
        )
      : [],
  );

  const metricSubjects = new Map(
    definitions.status === "ready"
      ? definitions.definitions.map(
          (definition) => [definition.key, localizedMetricSubject(definition, locale)] as const,
        )
      : [],
  );

  return (
    <ChatScreen
      state={state}
      cityState={city.status}
      lastMessage={lastMessage}
      locale={locale}
      metricNames={metricNames}
      metricSubjects={metricSubjects}
      onSend={(message) => {
        submit({ text: message });
      }}
      onCancel={cancel}
      onRetry={retry}
      onReloadCity={() => {
        reloadCity();

        if (definitions.status === "error") {
          reloadDefinitions();
        }
      }}
      onShowOnMap={onShowOnMap}
      onOpenMap={onOpenMap}
    />
  );
}
