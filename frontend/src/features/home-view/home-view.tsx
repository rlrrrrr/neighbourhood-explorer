import { ChatSection } from "./chat-section";
import { ConceptSection } from "./concept-section";
import type { EntryView } from "./entry-copy";
import { GardenBand } from "./garden-band";
import { HeroSection } from "./hero-section";
import { HomeFooter } from "./home-footer";
import { HomePhotoBand } from "./home-photo-band";
import { NeighborhoodsSection } from "./neighborhoods-section";
import { SourcesSection } from "./sources-section";
import { useSpecularHighlight } from "./use-specular-highlight";

interface HomeViewProps {
  onNavigate: (view: EntryView) => void;
  onPrompt: (text: string) => void;
  onOpenNeighborhood: (neighborhoodId: number) => void;
}

export function HomeView({ onNavigate, onPrompt, onOpenNeighborhood }: HomeViewProps) {
  useSpecularHighlight();

  return (
    <div className="home-view flex-1 overflow-clip">
      <HeroSection onPrompt={onPrompt} onOpenMap={() => onNavigate("map")} />
      <ConceptSection onOpenMap={() => onNavigate("map")} onOpenNeighborhood={onOpenNeighborhood} />
      <HomePhotoBand />
      <GardenBand name="damask" />
      <ChatSection onPrompt={onPrompt} />
      <GardenBand name="tulips" />
      <SourcesSection onOpenData={() => onNavigate("data")} />
      <GardenBand name="rosettes" />
      <NeighborhoodsSection />
      <HomeFooter onNavigate={onNavigate} />
    </div>
  );
}
