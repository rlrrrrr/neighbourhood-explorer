import { lazy, Suspense } from "react";
import { CatchBoundary } from "@tanstack/react-router";
import { Button } from "../../components/ui/button";
import { HomePrompt } from "./home-prompt";
import { WithoutMap } from "./without-map";

const HomeBackdropMap = lazy(() =>
  import("./home-backdrop-map").then((module) => ({ default: module.HomeBackdropMap })),
);

export function HeroSection({
  onPrompt,
  onOpenMap,
}: {
  onPrompt: (text: string) => void;
  onOpenMap: () => void;
}) {
  return (
    <section className="relative isolate flex min-h-[max(40rem,calc(100svh-4rem))] flex-col items-center px-4 pb-32 sm:px-8">
      <div aria-hidden="true" className="home-sky absolute inset-0" />
      <div className="home-backdrop absolute inset-0">
        <CatchBoundary getResetKey={() => "home-backdrop"} errorComponent={WithoutMap}>
          <Suspense fallback={null}>
            <HomeBackdropMap />
          </Suspense>
        </CatchBoundary>
      </div>
      <div className="relative z-10 mt-[clamp(2.5rem,10svh,8rem)] flex w-full max-w-4xl flex-col items-center text-center">
        <h1 className="text-[clamp(2.5rem,6.4vw,5rem)] leading-[1.02] font-bold tracking-[-0.035em] text-balance">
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
