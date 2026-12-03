import { useLocaleContext } from "fbtee";
import { localizedMetricName } from "../metrics/metric-presentation";
import { useCity } from "../metrics/use-city";
import { useMetricDefinitions } from "../metrics/use-metric-definitions";
import { judgmentLocale } from "./chat-locale";
import { ChatScreen } from "./chat-screen";
import { useChatTurn } from "./use-chat-turn";

interface ChatViewProps {
  onShowOnMap: (neighborhoodId: number) => void;
}

export function ChatView({ onShowOnMap }: ChatViewProps) {
  const { locale } = useLocaleContext();
  const { state: city, reload: reloadCity } = useCity();
  const { state: definitions, reload: reloadDefinitions } = useMetricDefinitions();

  const { state, lastMessage, submit, cancel, retry } = useChatTurn({
    cityId: city.status === "ready" ? city.city.plateCode : null,
    locale: judgmentLocale(locale),
  });

  const metricNames = new Map(
    definitions.status === "ready"
      ? definitions.definitions.map(
          (definition) => [definition.key, localizedMetricName(definition, locale)] as const,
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
      onSend={(message) => {
        void submit(message);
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
    />
  );
}
