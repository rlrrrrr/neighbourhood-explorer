import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vite-plus/test";
import "../../app/locale-runtime";
import type { ChatTurnResult } from "./chat-api-schema";
import { ChatScreen, type ChatScreenProps } from "./chat-screen";

const metricNames = new Map([
  ["cafes_density", "cafés"],
  ["nightlife", "vie nocturne"],
  ["greenery", "verdure"],
  ["population_density", "densité de population"],
]);

const result: ChatTurnResult = {
  matches: [
    {
      neighborhoodId: 1,
      name: "Caferağa Mahallesi",
      districtName: "Kadıköy",
      matchPercent: 82,
      isPartial: false,
      reasons: [{ metricKey: "cafes_density", effect: "positive" }],
      limits: [{ metricKey: "nightlife", effect: "negative" }],
    },
  ],
  reference: {
    neighborhoodId: 1,
    name: "Caferağa Mahallesi",
    districtName: "Kadıköy",
    profile: "own",
  },
  coverage: {
    approximated: ["calm"],
    uncertain: [{ metricKey: "nightlife" }],
    conflicts: ["population_density"],
    notCovered: ["price"],
  },
  actions: [
    {
      type: "ask",
      code: "direction_uncertain",
      options: [],
      metricKeys: ["nightlife"],
    },
    { type: "notice", code: "unsupported_price", options: [], metricKeys: [] },
  ],
  methodVersion: "preferences-v3",
};

function renderScreen(overrides: Partial<ChatScreenProps> = {}) {
  return renderToStaticMarkup(
    <ChatScreen
      state={{ status: "idle" }}
      cityState="ready"
      lastMessage=""
      locale="fr"
      metricNames={metricNames}
      onSend={() => {}}
      onCancel={() => {}}
      onRetry={() => {}}
      onReloadCity={() => {}}
      onShowOnMap={() => {}}
      {...overrides}
    />,
  );
}

describe("chat screen", () => {
  it("invites the visitor to describe a neighborhood and offers example messages", () => {
    const markup = renderScreen();

    expect(markup).toContain("Décris le quartier que tu cherches");
    expect(markup).toContain("Essaie par exemple");
    expect(markup).toContain("Calme");
    expect(markup).toContain("Cafés");
    expect(markup).toContain("Métro proche");
    expect(markup).toContain("Aucun résultat pour l&#x27;instant");
  });

  it("shows matches with their percentage, reasons, limits and map action", () => {
    const markup = renderScreen({ state: { status: "ready", result } });

    expect(markup).toContain("Caferağa Mahallesi");
    expect(markup).toContain("Kadıköy");
    expect(markup).toContain("82");
    expect(markup).toContain("Critères qui soutiennent ce quartier");
    expect(markup).toContain("cafés");
    expect(markup).toContain("Critères qui le pénalisent");
    expect(markup).toContain("vie nocturne");
    expect(markup).toContain("Tes goûts sont comparés à");
    expect(markup.match(/Voir sur la carte/g)).toHaveLength(1);
    expect(markup).toContain("preferences-v3");
  });

  it("asks for an uncertain direction and shows what the result covers", () => {
    const markup = renderScreen({ state: { status: "ready", result } });

    expect(markup).toContain("Plus ou moins de");
    expect(markup).toContain("Peu importe");
    expect(markup).toContain("Approximations");
    expect(markup).toContain("le calme");
    expect(markup).toContain("Souhaits contradictoires");
    expect(markup).toContain("densité de population");
    expect(markup).toContain("Le prix n&#x27;est pas encore pris en compte");
  });

  it("offers the neighborhoods of a district instead of guessing", () => {
    const districtResult: ChatTurnResult = {
      matches: [],
      reference: null,
      coverage: { approximated: [], uncertain: [], conflicts: [], notCovered: [] },
      actions: [
        {
          type: "ask",
          code: "reference_is_district",
          options: [
            { id: 2, name: "Caferağa Mahallesi", districtName: "Kadıköy", level: "neighborhood" },
            { id: 3, name: "Fenerbahçe Mahallesi", districtName: "Kadıköy", level: "neighborhood" },
          ],
          metricKeys: [],
        },
      ],
      methodVersion: "preferences-v3",
    };

    const markup = renderScreen({ state: { status: "ready", result: districtResult } });

    expect(markup).toContain("Ce nom est un district");
    expect(markup).toContain("Caferağa Mahallesi");
    expect(markup).toContain("Fenerbahçe Mahallesi");
  });

  it("opens a named neighborhood without showing a match list", () => {
    const openResult: ChatTurnResult = {
      matches: [],
      reference: null,
      coverage: { approximated: [], uncertain: [], conflicts: [], notCovered: [] },
      actions: [
        {
          type: "open",
          code: "neighborhood",
          options: [
            { id: 2, name: "Caferağa Mahallesi", districtName: "Kadıköy", level: "neighborhood" },
          ],
          metricKeys: [],
        },
      ],
      methodVersion: "preferences-v3",
    };

    const markup = renderScreen({ state: { status: "ready", result: openResult } });

    expect(markup).toContain("J&#x27;ouvre");
    expect(markup).toContain("Caferağa Mahallesi");
    expect(markup).toContain("Voir sur la carte");
  });

  it("keeps the suggestions visible when the assistant is unavailable", () => {
    const markup = renderScreen({
      state: { status: "error", code: "ai_unavailable", detail: null },
      lastMessage: "Un quartier calme",
    });

    expect(markup).toContain("indisponible");
    expect(markup).toContain("Calme");
    expect(markup).toContain("Réessayer");
  });

  it("does not offer to retry a message that is out of scope", () => {
    const markup = renderScreen({
      state: { status: "error", code: "not_neighborhood_request", detail: null },
      lastMessage: "Quelle heure est-il ?",
    });

    expect(markup).toContain("ne décrit pas un quartier");
    expect(markup).not.toContain("Réessayer");
  });

  it("shows the current pipeline stage and a cancel action", () => {
    const markup = renderScreen({
      state: { status: "running", jobId: "job-1", stage: "scoring" },
    });

    expect(markup).toContain("classe les quartiers");
    expect(markup).toContain("Annuler");
  });

  it("blocks the composer and offers a retry when the city cannot be loaded", () => {
    const markup = renderScreen({ cityState: "error" });

    expect(markup).toContain("La ville n&#x27;est pas disponible");
    expect(markup).toContain("Réessayer");
    expect(markup).toContain("disabled");
  });
});
