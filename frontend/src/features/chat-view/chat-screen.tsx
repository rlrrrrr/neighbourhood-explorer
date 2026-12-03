import { fbt } from "fbtee";
import { Button } from "../../components/ui/button";
import type { ChatAction, ChatCoverage, ChatMatch, ChatTurnResult } from "./chat-api-schema";
import { ChatComposer } from "./chat-composer";
import {
  chatErrorMessage,
  chatStageLabel,
  clarificationMessage,
  conceptLabel,
  isAiUnavailableCode,
  metricNameFor,
  unsupportedAspectLabel,
  type DirectionTarget,
} from "./chat-copy";
import { CHAT_SUGGESTIONS } from "./chat-suggestions";
import type { ChatTurnState } from "./use-chat-turn";

type CityState = "loading" | "ready" | "error";

export interface ChatScreenProps {
  state: ChatTurnState;
  cityState: CityState;
  lastMessage: string;
  locale: string;
  metricNames: ReadonlyMap<string, string>;
  onSend: (message: string) => void;
  onCancel: () => void;
  onRetry: () => void;
  onReloadCity: () => void;
  onShowOnMap: (neighborhoodId: number) => void;
}

function metricList(
  metricKeys: readonly string[],
  metricNames: ReadonlyMap<string, string>,
): string {
  return metricKeys.map((metricKey) => metricNameFor(metricKey, metricNames)).join(", ");
}

function optionMessage(option: { name: string; districtName?: string | null }): string {
  return [option.name, option.districtName].filter(Boolean).join(" ");
}

function percentLabel(matchPercent: number, locale: string): string {
  return new Intl.NumberFormat(locale, {
    style: "percent",
    maximumFractionDigits: 0,
  }).format(matchPercent / 100);
}

function MatchCard({
  match,
  rank,
  locale,
  metricNames,
  onShowOnMap,
}: {
  match: ChatMatch;
  rank: number;
  locale: string;
  metricNames: ReadonlyMap<string, string>;
  onShowOnMap: (neighborhoodId: number) => void;
}) {
  return (
    <li
      className={
        rank === 1
          ? "grain rounded-2xl bg-surface p-5 shadow-elevated ring-2 ring-action/60"
          : "grain rounded-2xl bg-surface p-5 shadow-elevated"
      }
    >
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <span className="text-xs font-semibold tabular-nums text-text-secondary">{rank}</span>
        <h2 className="text-lg font-bold">{match.name}</h2>
        <span className="text-sm text-text-secondary">{match.districtName}</span>
        <span className="ms-auto rounded-full bg-highlight px-3 py-0.5 text-sm font-bold tabular-nums text-highlight-text">
          {percentLabel(match.matchPercent, locale)}
        </span>
      </div>

      {match.isPartial && (
        <p className="mt-2 text-xs text-text-secondary">
          <fbt desc="Badge on a match card when some criteria could not be evaluated">
            Estimation partielle : certaines données manquent pour ce quartier.
          </fbt>
        </p>
      )}

      {match.reasons.length > 0 && (
        <p className="mt-3 text-sm">
          <span className="font-semibold">
            <fbt desc="Label before the list of criteria that support a match">
              Critères qui soutiennent ce quartier :
            </fbt>
          </span>{" "}
          {metricList(
            match.reasons.map((reason) => reason.metricKey),
            metricNames,
          )}
        </p>
      )}

      {match.limits.length > 0 && (
        <p className="mt-1 text-sm text-text-secondary">
          <span className="font-semibold">
            <fbt desc="Label before the list of criteria that work against a match">
              Critères qui le pénalisent :
            </fbt>
          </span>{" "}
          {metricList(
            match.limits.map((limit) => limit.metricKey),
            metricNames,
          )}
        </p>
      )}

      <Button
        variant="outline"
        size="sm"
        className="mt-4"
        onClick={() => onShowOnMap(match.neighborhoodId)}
      >
        <fbt desc="Button opening the map on a matched neighborhood">Voir sur la carte</fbt>
      </Button>
    </li>
  );
}

function OptionButtons({
  action,
  onSend,
}: {
  action: ChatAction;
  onSend: (message: string) => void;
}) {
  return (
    <ul className="mt-3 flex flex-wrap gap-2">
      {action.options.map((option) => (
        <li key={option.id}>
          <Button variant="outline" size="sm" onClick={() => onSend(optionMessage(option))}>
            {option.name}
            {option.districtName && (
              <span className="text-text-secondary"> · {option.districtName}</span>
            )}
          </Button>
        </li>
      ))}
    </ul>
  );
}

function AskAction({ action, onSend }: { action: ChatAction; onSend: (message: string) => void }) {
  switch (action.code) {
    case "reference_is_district":
      return (
        <section className="rounded-2xl bg-surface p-5 shadow-elevated">
          <h2 className="font-semibold">
            <fbt desc="Question shown when the person named a district instead of a neighborhood">
              Ce nom est un district. Choisis un quartier précis :
            </fbt>
          </h2>
          <OptionButtons action={action} onSend={onSend} />
        </section>
      );
    case "reference_ambiguous":
      return (
        <section className="rounded-2xl bg-surface p-5 shadow-elevated">
          <h2 className="font-semibold">
            <fbt desc="Question shown when several neighborhoods share the same name">
              Plusieurs quartiers correspondent à ce nom. Lequel veux-tu utiliser ?
            </fbt>
          </h2>
          <OptionButtons action={action} onSend={onSend} />
        </section>
      );
    case "reference_not_found":
      return (
        <section className="rounded-2xl bg-surface p-5 shadow-elevated">
          <p className="text-sm">
            <fbt desc="Message shown when the named neighborhood cannot be found in the city">
              Je ne trouve pas ce quartier dans cette ville. Essaie un autre nom de mahalle, ou
              décris simplement ce que tu cherches.
            </fbt>
          </p>
        </section>
      );
    case "clarify":
      return (
        <section className="rounded-2xl bg-surface p-5 shadow-elevated">
          <p className="text-sm">
            <fbt desc="Message shown when the request needs more detail to produce matches">
              Précise ce qui compte le plus pour toi : l'ambiance, les commerces, la verdure ou les
              transports.
            </fbt>
          </p>
        </section>
      );
    default:
      return null;
  }
}

function Clarifications({
  coverage,
  original,
  metricNames,
  onSend,
}: {
  coverage: ChatCoverage;
  original: string;
  metricNames: ReadonlyMap<string, string>;
  onSend: (message: string) => void;
}) {
  if (coverage.uncertain.length === 0) {
    return null;
  }

  return (
    <section className="rounded-2xl bg-surface p-5 shadow-elevated">
      <h2 className="font-semibold">
        <fbt desc="Heading of the clarification questions about uncertain criteria">
          Aide-moi à préciser :
        </fbt>
      </h2>
      <ul className="mt-4 flex flex-col gap-4">
        {coverage.uncertain.map((clarification) => {
          const name = metricNameFor(clarification.metricKey, metricNames);

          return (
            <li key={clarification.metricKey}>
              <p className="text-sm">
                <fbt desc="Question asking whether the person wants more or less of a metric">
                  Plus ou moins de <fbt:param name="metric">{name}</fbt:param> ?
                </fbt>
              </p>
              <ul className="mt-2 flex flex-wrap gap-2">
                {(
                  [
                    ["high", "Plus"],
                    ["low", "Moins"],
                    ["any", "Peu importe"],
                  ] as const satisfies ReadonlyArray<readonly [DirectionTarget, string]>
                ).map(([target, label]) => (
                  <li key={target}>
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() =>
                        onSend(
                          clarificationMessage({
                            original,
                            metricName: name,
                            target,
                          }),
                        )
                      }
                    >
                      {label}
                    </Button>
                  </li>
                ))}
              </ul>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

function CoverageNote({
  coverage,
  metricNames,
}: {
  coverage: ChatCoverage;
  metricNames: ReadonlyMap<string, string>;
}) {
  const hasApproximated = coverage.approximated.length > 0;
  const hasConflicts = coverage.conflicts.length > 0;
  const hasUncovered = coverage.notCovered.length > 0;

  if (!hasApproximated && !hasConflicts && !hasUncovered) {
    return null;
  }

  return (
    <section className="rounded-2xl border border-border p-4 text-sm text-text-secondary">
      <h2 className="font-semibold text-text">
        <fbt desc="Heading of the note explaining what the match result covers">À savoir</fbt>
      </h2>
      <ul className="mt-2 flex flex-col gap-1">
        {hasApproximated && (
          <li>
            <fbt desc="Coverage note: some criteria were understood through an approximate concept">
              Approximations :
            </fbt>{" "}
            {coverage.approximated.map((conceptKey) => conceptLabel(conceptKey)).join(", ")}
          </li>
        )}
        {hasConflicts && (
          <li>
            <fbt desc="Coverage note: some criteria were mentioned with contradictory directions">
              Souhaits contradictoires :
            </fbt>{" "}
            {metricList(coverage.conflicts, metricNames)}
          </li>
        )}
        {hasUncovered && (
          <li>
            <fbt desc="Coverage note: an aspect of the request is not measured yet">
              Pas encore pris en compte :
            </fbt>{" "}
            {coverage.notCovered.map((aspect) => unsupportedAspectLabel(aspect)).join(", ")}
          </li>
        )}
      </ul>
    </section>
  );
}

function ChatResult({
  result,
  lastMessage,
  locale,
  metricNames,
  onSend,
  onShowOnMap,
}: {
  result: ChatTurnResult;
  lastMessage: string;
  locale: string;
  metricNames: ReadonlyMap<string, string>;
  onSend: (message: string) => void;
  onShowOnMap: (neighborhoodId: number) => void;
}) {
  const openAction = result.actions.find((action) => action.type === "open");
  const openedPlace = openAction?.options[0] ?? null;
  const reference = result.reference ?? null;
  const askActions = result.actions.filter((action) => action.type === "ask");
  const notices = result.actions.filter((action) => action.type === "notice");

  return (
    <section className="mt-8 flex flex-col gap-5" aria-live="polite">
      {reference && (
        <p className="text-sm text-text-secondary">
          <fbt desc="Sentence showing which neighborhood the person's tastes are compared to">
            Tes goûts sont comparés à <fbt:param name="name">{reference.name}</fbt:param> (
            <fbt:param name="district">{reference.districtName}</fbt:param>).
          </fbt>
        </p>
      )}

      {openedPlace && (
        <section className="rounded-2xl bg-surface p-5 shadow-elevated">
          <p className="text-sm">
            <fbt desc="Sentence shown when the message only names a neighborhood">
              J'ouvre <fbt:param name="name">{openedPlace.name}</fbt:param> sur la carte.
            </fbt>
          </p>
          <Button
            variant="outline"
            size="sm"
            className="mt-3"
            onClick={() => onShowOnMap(openedPlace.id)}
          >
            <fbt desc="Button opening the named neighborhood on the map">Voir sur la carte</fbt>
          </Button>
        </section>
      )}

      {result.matches.length > 0 && (
        <ol className="flex flex-col gap-4">
          {result.matches.map((match, index) => (
            <MatchCard
              key={match.neighborhoodId}
              match={match}
              rank={index + 1}
              locale={locale}
              metricNames={metricNames}
              onShowOnMap={onShowOnMap}
            />
          ))}
        </ol>
      )}

      {askActions
        .filter((action) => action.code !== "direction_uncertain")
        .map((action) => (
          <AskAction key={`${action.type}-${action.code}`} action={action} onSend={onSend} />
        ))}

      <Clarifications
        coverage={result.coverage}
        original={lastMessage}
        metricNames={metricNames}
        onSend={onSend}
      />

      {notices.map((notice) =>
        notice.code === "unsupported_price" ? (
          <section
            key={`${notice.type}-${notice.code}`}
            className="rounded-2xl border border-border p-4 text-sm text-text-secondary"
          >
            <fbt desc="Notice shown when the person mentions price, which the MVP does not measure">
              Le prix n'est pas encore pris en compte : les résultats ne portent que sur les
              commerces, la verdure, les transports et l'environnement.
            </fbt>
          </section>
        ) : null,
      )}

      <CoverageNote coverage={result.coverage} metricNames={metricNames} />

      <details className="text-sm text-text-secondary">
        <summary className="cursor-pointer font-semibold text-text">
          <fbt desc="Disclosure title explaining how the match result is computed">
            Comment ce résultat est calculé
          </fbt>
        </summary>
        <p className="mt-2">
          <fbt desc="Explanation of the match result method">
            L'assistant lit ta demande, puis le code applique des seuils explicites et classe les
            quartiers de la ville. Le pourcentage est un indice relatif à la ville, pas une
            probabilité.
          </fbt>{" "}
          <fbt desc="Label showing the matching method version">
            Méthode <fbt:param name="version">{result.methodVersion}</fbt:param>.
          </fbt>
        </p>
      </details>
    </section>
  );
}

export function ChatScreen({
  state,
  cityState,
  lastMessage,
  locale,
  metricNames,
  onSend,
  onCancel,
  onRetry,
  onReloadCity,
  onShowOnMap,
}: ChatScreenProps) {
  const canWrite = cityState === "ready";

  return (
    <div className="mx-auto flex w-full max-w-2xl flex-1 flex-col px-4 py-12 sm:px-8">
      <h1 className="text-2xl font-bold tracking-tight text-balance">
        <fbt desc="Title of the chat view, above the input">Décris le quartier que tu cherches</fbt>
      </h1>
      <p className="mt-2 text-sm text-text-secondary">
        <fbt desc="Subtitle explaining that the chat produces a match result">
          Écris ce qui compte pour toi : l'assistant compare les quartiers de la ville et t'explique
          ses choix.
        </fbt>
      </p>

      <div className="mt-6">
        <ChatComposer onSubmit={onSend} disabled={!canWrite} />
      </div>

      {cityState === "error" && (
        <section className="mt-4 rounded-2xl border border-border p-4 text-sm">
          <p>
            <fbt desc="Error shown in the chat when the city cannot be loaded">
              La ville n'est pas disponible pour le moment. Le chat en a besoin pour chercher des
              quartiers.
            </fbt>
          </p>
          <Button variant="outline" size="sm" className="mt-3" onClick={onReloadCity}>
            <fbt desc="Button retrying the city request">Réessayer</fbt>
          </Button>
        </section>
      )}

      <section className="mt-4">
        <h2 className="text-xs font-semibold text-text-secondary">
          <fbt desc="Label above the example messages in the chat view">Essaie par exemple</fbt>
        </h2>
        <ul className="mt-2 flex flex-wrap gap-2">
          {CHAT_SUGGESTIONS.map((suggestion) => (
            <li key={suggestion.key}>
              <Button
                size="sm"
                variant="outline"
                disabled={!canWrite}
                onClick={() => onSend(suggestion.message())}
              >
                {suggestion.label()}
              </Button>
            </li>
          ))}
        </ul>
      </section>

      {(state.status === "starting" || state.status === "running") && (
        <section
          className="mt-6 flex items-center gap-3 rounded-2xl bg-surface p-4 text-sm shadow-elevated"
          role="status"
        >
          <span className="size-2 animate-pulse rounded-full bg-action" aria-hidden="true" />
          <p className="flex-1">
            {state.status === "starting"
              ? fbt("Je lance l'analyse…", "Chat status while the turn is submitted")
              : chatStageLabel(state.stage)}
          </p>
          <Button variant="ghost" size="sm" onClick={onCancel}>
            <fbt desc="Button cancelling the running chat analysis">Annuler</fbt>
          </Button>
        </section>
      )}

      {state.status === "error" && (
        <section className="mt-6 rounded-2xl border border-border p-4 text-sm" role="alert">
          <p>{chatErrorMessage(state.code)}</p>
          {isAiUnavailableCode(state.code) && (
            <p className="mt-2 text-xs text-text-secondary">
              <fbt desc="Hint shown when the AI is unavailable, pointing to the static suggestions">
                Les suggestions ci-dessus restent disponibles dès que l'assistant revient.
              </fbt>
            </p>
          )}
          <div className="mt-3 flex flex-wrap gap-2">
            {lastMessage.length > 0 &&
              state.code !== "invalid_text" &&
              state.code !== "not_neighborhood_request" && (
                <Button variant="outline" size="sm" onClick={onRetry}>
                  <fbt desc="Button retrying the last chat message">Réessayer</fbt>
                </Button>
              )}
          </div>
        </section>
      )}

      {state.status === "ready" && (
        <ChatResult
          result={state.result}
          lastMessage={lastMessage}
          locale={locale}
          metricNames={metricNames}
          onSend={onSend}
          onShowOnMap={onShowOnMap}
        />
      )}

      {state.status === "idle" && (
        <p className="mt-6 text-xs text-text-secondary">
          <fbt desc="Empty state shown before the first chat message">
            Aucun résultat pour l'instant : décris le quartier que tu cherches pour commencer.
          </fbt>
        </p>
      )}
    </div>
  );
}
