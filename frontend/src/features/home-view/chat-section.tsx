import { useEffect, useState } from "react";
import { fbs, fbt } from "fbtee";
import { RotateCcw } from "lucide-react";
import { Button } from "../../components/ui/button";
import { chatStageLabel } from "../chat-view/chat-copy";
import { entryDescription } from "./entry-copy";
import { SectionHeading } from "./section-heading";

/*
 * L'exemple rejoue le vrai déroulé du chat : une description, les étapes de l'analyse, puis les
 * quartiers classés avec ce qui les soutient ou les pénalise, et une question de précision.
 */
type ExampleStage = "understanding" | "matching" | "done";

const STAGE_DURATION_MS = 1200;

function prefersReducedMotion() {
  return typeof matchMedia === "function" && matchMedia("(prefers-reduced-motion: reduce)").matches;
}

function useExampleStage(replay: number): ExampleStage {
  const [stage, setStage] = useState<ExampleStage>(() =>
    prefersReducedMotion() ? "done" : "understanding",
  );

  useEffect(() => {
    if (prefersReducedMotion()) {
      setStage("done");

      return;
    }

    setStage("understanding");

    const toMatching = setTimeout(() => setStage("matching"), STAGE_DURATION_MS);
    const toDone = setTimeout(() => setStage("done"), STAGE_DURATION_MS * 2);

    return () => {
      clearTimeout(toMatching);
      clearTimeout(toDone);
    };
  }, [replay]);

  return stage;
}

const EXAMPLE_METRICS = {
  sea: () => fbs("Proximité de la mer", "Criterion name in the home chat example"),
  cafes: () => fbs("Cafés", "Criterion name in the home chat example"),
  quiet: () => fbs("Calme", "Criterion name in the home chat example"),
  transit: () => fbs("Transports", "Criterion name in the home chat example"),
};

const EXAMPLE_MATCHES = [
  {
    name: "Moda",
    district: "Kadıköy",
    percent: "92 %",
    supports: [EXAMPLE_METRICS.sea, EXAMPLE_METRICS.cafes],
    limits: [EXAMPLE_METRICS.transit],
  },
  {
    name: "Cihangir",
    district: "Beyoğlu",
    percent: "84 %",
    supports: [EXAMPLE_METRICS.sea, EXAMPLE_METRICS.quiet],
    limits: [EXAMPLE_METRICS.cafes],
  },
] as const;

function stepDelay(index: number) {
  return { animationDelay: `${index * 140}ms` };
}

function joinNames(names: ReadonlyArray<() => string>) {
  return names.map((name) => name()).join(", ");
}

function ExampleMatch({ match, rank }: { match: (typeof EXAMPLE_MATCHES)[number]; rank: number }) {
  return (
    <li
      className={
        rank === 1
          ? "grain home-reveal rounded-2xl bg-surface p-5 shadow-elevated ring-2 ring-action/60"
          : "grain home-reveal rounded-2xl bg-surface p-5 shadow-elevated"
      }
      style={stepDelay(rank)}
    >
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
        <span className="text-xs font-semibold tabular-nums text-text-secondary">{rank}</span>
        <h3 className="text-lg font-bold">{match.name}</h3>
        <span className="text-sm text-text-secondary">{match.district}</span>
        <span className="ms-auto rounded-full bg-highlight px-3 py-0.5 text-sm font-bold tabular-nums text-highlight-text">
          {match.percent}
        </span>
      </div>
      <p className="mt-3 text-sm">
        <span className="font-semibold">
          <fbt desc="Label before the list of criteria that support a match">
            Critères qui soutiennent ce quartier :
          </fbt>
        </span>{" "}
        {joinNames(match.supports)}
      </p>
      <p className="mt-1 text-sm text-text-secondary">
        <span className="font-semibold">
          <fbt desc="Label before the list of criteria that work against a match">
            Critères qui le pénalisent :
          </fbt>
        </span>{" "}
        {joinNames(match.limits)}
      </p>
    </li>
  );
}

function ExampleChoice({ children }: { children: string }) {
  return (
    <span className="inline-flex min-h-9 items-center rounded-full border border-border px-4 text-sm font-medium">
      {children}
    </span>
  );
}

export function ChatSection({ onPrompt }: { onPrompt: (text: string) => void }) {
  const [replay, setReplay] = useState(0);
  const stage = useExampleStage(replay);
  const [draft, setDraft] = useState("");

  return (
    <section className="relative isolate overflow-clip">
      <span
        aria-hidden="true"
        className="motif-ornament motif-carnation -end-1 -top-1 -z-10 h-28 w-20 -rotate-12 xl:start-[max(-3rem,calc(50%-49rem))] xl:end-auto xl:-top-2 xl:h-[26rem] xl:w-52 xl:rotate-12"
      />
      <div className="mx-auto grid w-full max-w-6xl grid-cols-[minmax(0,1fr)] gap-10 px-4 py-20 sm:px-8 lg:grid-cols-[repeat(2,minmax(0,1fr))] lg:items-center lg:gap-12 lg:py-28">
        <div>
          <SectionHeading
            label={<fbt desc="Label above the chat section of the home page">Le chat</fbt>}
            title={
              <fbt desc="Title of the chat section of the home page">Dis-le avec tes mots.</fbt>
            }
          />
          <p className="mt-4 text-lg text-text-secondary">{entryDescription("chat")}</p>
        </div>
        <div>
          <div className="flex items-center justify-between gap-4">
            <span className="text-sm text-text-secondary">
              <fbt desc="Label marking the conversation as an example">Exemple</fbt>
            </span>
            <Button variant="ghost" size="sm" onClick={() => setReplay((count) => count + 1)}>
              <RotateCcw aria-hidden="true" className="size-4" />
              <fbt desc="Button replaying the example conversation">Rejouer</fbt>
            </Button>
          </div>
          <div key={replay} className="mt-3 flex min-h-[27rem] flex-col gap-4">
            <p className="home-reveal m-0 max-w-[85%] self-end rounded-3xl rounded-ee-md bg-action px-5 py-3 text-action-text">
              <fbt desc="Example message typed by a user on the home page">
                Je veux marcher jusqu'à la mer et trouver des cafés.
              </fbt>
            </p>
            {stage !== "done" && (
              <section
                className="home-reveal flex items-center gap-3 rounded-2xl bg-surface p-4 text-sm shadow-elevated"
                style={{ animationDelay: "300ms" }}
                role="status"
              >
                <span className="size-2 animate-pulse rounded-full bg-action" aria-hidden="true" />
                <p className="m-0 flex-1">{chatStageLabel(stage)}</p>
              </section>
            )}
            {stage === "done" && (
              <>
                <ol className="m-0 flex list-none flex-col gap-3 p-0">
                  {EXAMPLE_MATCHES.map((match, index) => (
                    <ExampleMatch key={match.name} match={match} rank={index + 1} />
                  ))}
                </ol>
                <section
                  className="home-reveal rounded-2xl bg-surface p-5 shadow-elevated"
                  style={stepDelay(3)}
                >
                  <h3 className="font-semibold">
                    <fbt desc="Heading of the clarification questions about uncertain criteria">
                      Aide-moi à préciser :
                    </fbt>
                  </h3>
                  <p className="mt-3 text-sm">
                    <fbt desc="Question asking whether the person wants more or less of a metric">
                      Plus ou moins de{" "}
                      <fbt:param name="metric">
                        {fbs("calme", "Criterion subject in the home chat example")}
                      </fbt:param>{" "}
                      ?
                    </fbt>
                  </p>
                  <div className="mt-2 flex flex-wrap gap-2">
                    <ExampleChoice>
                      {fbs("Plus", "Answer meaning more of a criterion")}
                    </ExampleChoice>
                    <ExampleChoice>
                      {fbs("Moins", "Answer meaning less of a criterion")}
                    </ExampleChoice>
                    <ExampleChoice>
                      {fbs("Peu importe", "Answer meaning no preference on a criterion")}
                    </ExampleChoice>
                  </div>
                </section>
              </>
            )}
          </div>
          <div className="mt-6">
            <form
              onSubmit={(event) => {
                event.preventDefault();
                const text = draft.trim();

                if (text) onPrompt(text);
              }}
              className="flex gap-2"
            >
              <input
                value={draft}
                onChange={(event) => setDraft(event.target.value)}
                maxLength={500}
                aria-label={fbs(
                  "Décris le quartier que tu cherches",
                  "Accessibility label of the chat input",
                )}
                placeholder={fbs(
                  "Ex. un quartier calme avec des cafés, près du métro",
                  "Placeholder of the chat input, with an example search",
                )}
                className="min-h-12 min-w-0 flex-1 rounded-full border border-border bg-surface px-5 text-base placeholder:text-text-secondary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
              />
              <Button type="submit" size="lg">
                {fbt("Envoyer", "Button sending a search criterion from the home page")}
              </Button>
            </form>
          </div>
        </div>
      </div>
    </section>
  );
}
