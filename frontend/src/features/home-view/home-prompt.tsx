import { useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { fbs } from "fbtee";
import { ArrowUp } from "lucide-react";
import { Button } from "../../components/ui/button";

export function HomePrompt({ onPrompt }: { onPrompt: (text: string) => void }) {
  const [draft, setDraft] = useState("");
  const inputRef = useRef<HTMLTextAreaElement>(null);

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const text = draft.trim();

    if (text.length === 0) {
      inputRef.current?.focus();

      return;
    }

    onPrompt(text);
  }

  function handleKeyDown(event: KeyboardEvent<HTMLTextAreaElement>) {
    if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault();
      event.currentTarget.form?.requestSubmit();
    }
  }

  return (
    <form onSubmit={handleSubmit} className="w-full">
      <label htmlFor="home-prompt" className="home-hero-ink-secondary block text-base sm:text-lg">
        <fbt desc="Title of the chat view, above the input">Décris le quartier que tu cherches</fbt>
      </label>
      <div className="home-prompt mt-5 flex items-center gap-2 rounded-[2rem] border border-border bg-surface p-2 text-start focus-within:outline-2 focus-within:outline-offset-2 focus-within:outline-accent">
        <textarea
          ref={inputRef}
          id="home-prompt"
          value={draft}
          onChange={(event) => setDraft(event.target.value)}
          onKeyDown={handleKeyDown}
          rows={1}
          maxLength={500}
          placeholder={fbs(
            "Ex. un quartier calme avec des cafés, près du métro",
            "Placeholder of the chat input, with an example search",
          )}
          className="field-sizing-content max-h-40 min-h-12 min-w-0 flex-1 resize-none overflow-y-auto bg-transparent px-4 py-3 text-base outline-none placeholder:text-text-secondary sm:text-lg"
        />
        <Button type="submit" size="lg" className="shrink-0 rounded-full max-sm:size-12 max-sm:p-0">
          <ArrowUp aria-hidden="true" className="size-5 sm:hidden" />
          <span className="max-sm:sr-only">
            <fbt desc="Button sending the description typed on the home page">Chercher</fbt>
          </span>
        </Button>
      </div>
    </form>
  );
}
