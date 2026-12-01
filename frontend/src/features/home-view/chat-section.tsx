import { useState, type FormEvent } from "react";
import { fbs, fbt } from "fbtee";
import { RotateCcw } from "lucide-react";
import { Button } from "../../components/ui/button";
import { entryDescription } from "./entry-copy";
import { SectionHeading } from "./section-heading";

const SUGGESTED_CRITERIA = [
  { key: "quiet", label: () => fbs("Au calme", "Suggested search criterion on the home page") },
  {
    key: "transit",
    label: () => fbs("Près des transports", "Suggested search criterion on the home page"),
  },
  {
    key: "green",
    label: () => fbs("Des espaces verts", "Suggested search criterion on the home page"),
  },
] as const;

/* Les trois temps de l'exemple apparaissent l'un après l'autre. */
const REPLY_DELAY = { animationDelay: "700ms" };
const SUGGESTIONS_DELAY = { animationDelay: "1300ms" };

export function ChatSection({ onPrompt }: { onPrompt: (text: string) => void }) {
  const [draft, setDraft] = useState("");
  const [replay, setReplay] = useState(0);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const text = draft.trim();

    if (text.length > 0) {
      onPrompt(text);
    }
  }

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
          <div key={replay} className="mt-3 flex flex-col items-start gap-3">
            <p className="home-reveal m-0 max-w-[85%] self-end rounded-3xl rounded-ee-md bg-action px-5 py-3 text-action-text">
              <fbt desc="Example message typed by a user on the home page">
                Je veux marcher jusqu'à la mer et trouver des cafés.
              </fbt>
            </p>
            <p
              className="home-reveal m-0 max-w-[85%] rounded-3xl rounded-es-md border border-border bg-surface px-5 py-3"
              style={REPLY_DELAY}
            >
              <fbt desc="Example reply shown on the home page">
                Je retiens deux critères : la proximité de la mer et les cafés. Un autre ?
              </fbt>
            </p>
            <ul
              className="home-reveal flex list-none flex-wrap gap-2 p-0"
              style={SUGGESTIONS_DELAY}
            >
              {SUGGESTED_CRITERIA.map((criterion) => (
                <li key={criterion.key}>
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={() => onPrompt(String(criterion.label()))}
                  >
                    {criterion.label()}
                  </Button>
                </li>
              ))}
            </ul>
          </div>
          <form onSubmit={handleSubmit} className="mt-6 flex gap-2">
            <input
              value={draft}
              onChange={(event) => setDraft(event.target.value)}
              maxLength={500}
              aria-label={fbs("Ajoute un critère", "Input adding a search criterion")}
              placeholder={fbs("Ajoute un critère", "Input adding a search criterion")}
              className="min-h-12 min-w-0 flex-1 rounded-full border border-border bg-surface px-5 text-base placeholder:text-text-secondary focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
            />
            <Button type="submit" size="lg">
              {fbt("Envoyer", "Button sending a search criterion from the home page")}
            </Button>
          </form>
        </div>
      </div>
    </section>
  );
}
