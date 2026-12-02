import { Button } from "../../components/ui/button";
import { HeroParallax } from "./hero-parallax";
import { HomePrompt } from "./home-prompt";

export function HeroSection({
  onPrompt,
  onOpenMap,
}: {
  onPrompt: (text: string) => void;
  onOpenMap: () => void;
}) {
  return (
    <section className="relative isolate flex min-h-[max(40rem,100svh)] flex-col items-center px-4 pt-14 pb-32 max-lg:pt-24 sm:px-8">
      <HeroParallax />
      <div className="relative z-30 mt-[clamp(2.5rem,10svh,8rem)] flex w-full max-w-4xl flex-col items-center text-center">
        <h1 className="home-hero-ink text-[clamp(2.25rem,5vw,4.25rem)] leading-[1.02] font-bold tracking-[-0.035em] text-balance">
          <fbt desc="Headline of the home page">Trouve le quartier qui te ressemble.</fbt>
        </h1>
        <div className="mt-6 w-full max-w-2xl sm:mt-8">
          <HomePrompt onPrompt={onPrompt} />
        </div>
        <Button variant="outline" className="mt-8 bg-surface! shadow-elevated" onClick={onOpenMap}>
          <fbt desc="Call to action opening the map view">Explorer la carte</fbt>
        </Button>
      </div>
    </section>
  );
}
