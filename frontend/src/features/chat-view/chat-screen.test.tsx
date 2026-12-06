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

const metricSubjects = new Map([
  ["cafes_density", "les cafés"],
  ["nightlife", "la vie nocturne"],
  ["greenery", "la verdure"],
  ["population_density", "la densité de population"],
]);

const emptyCoverage = { approximated: [], uncertain: [], conflicts: [], notCovered: [] };

const result: ChatTurnResult = {
  message: "J'ai compris : le calme.",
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
    level: "neighborhood",
    profile: "own",
  },
  coverage: {
    approximated: ["calm"],
    uncertain: [{ metricKey: "nightlife" }],
    conflicts: ["population_density"],
    notCovered: [{ topic: "price" }],
  },
  actions: [
    {
      type: "ask",
      code: "direction_uncertain",
      options: [],
      metricKeys: ["nightlife"],
    },
  ],
  methodVersion: "preferences-v4",
};

function renderScreen(overrides: Partial<ChatScreenProps> = {}) {
  return renderToStaticMarkup(
    <ChatScreen
      state={{ status: "idle" }}
      cityState="ready"
      lastMessage=""
      locale="fr"
      metricNames={metricNames}
      metricSubjects={metricSubjects}
      onSend={() => {}}
      onCancel={() => {}}
      onRetry={() => {}}
      onReloadCity={() => {}}
      onShowOnMap={() => {}}
      onOpenMap={() => {}}
      {...overrides}
    />,
  );
}

describe("chat screen", () => {
  it("invites the visitor to describe a neighborhood without criterion suggestions", () => {
    const markup = renderScreen();

    expect(markup).toContain("Décris le quartier que tu cherches");
    expect(markup).toContain("Aucun résultat pour l&#x27;instant");
    expect(markup).not.toContain("Essaie par exemple");
    expect(markup).not.toContain("Métro proche");
  });

  it("shows the composed message, matches, reasons, limits and map action", () => {
    const markup = renderScreen({ state: { status: "ready", result } });

    expect(markup).toContain("J&#x27;ai compris : le calme.");
    expect(markup).toContain("Caferağa Mahallesi");
    expect(markup).toContain("Kadıköy");
    expect(markup).toContain("82");
    expect(markup).toContain("Critères qui soutiennent ce quartier");
    expect(markup).toContain("cafés");
    expect(markup).toContain("Critères qui le pénalisent");
    expect(markup).toContain("vie nocturne");
    expect(markup).toContain("Tes goûts sont comparés à");
    expect(markup.match(/Voir sur la carte/g)).toHaveLength(1);
    expect(markup).toContain("preferences-v4");
  });

  it("asks for an uncertain direction and shows what the result covers", () => {
    const markup = renderScreen({ state: { status: "ready", result } });

    expect(markup).toContain("Plus ou moins de");
    expect(markup).toContain("Peu importe");
    expect(markup).toContain("Approximations");
    expect(markup).toContain("le calme");
    expect(markup).toContain("Souhaits contradictoires");
    expect(markup).toContain("densité de population");
    expect(markup).toContain("le prix");
  });

  it("labels a district reference with the district average chip", () => {
    const districtResult: ChatTurnResult = {
      ...result,
      matches: [],
      reference: {
        name: "Kadıköy",
        districtName: null,
        level: "district",
        profile: "district_weighted_mean",
      },
      coverage: emptyCoverage,
      actions: [],
    };

    const markup = renderScreen({ state: { status: "ready", result: districtResult } });

    expect(markup).toContain("Moyenne du district");
    expect(markup).toContain("Kadıköy");
  });

  it("offers the matching places instead of guessing on an ambiguous name", () => {
    const ambiguousResult: ChatTurnResult = {
      message: "J'ai besoin d'une précision avant de classer les quartiers.",
      matches: [],
      reference: null,
      coverage: emptyCoverage,
      actions: [
        {
          type: "ask",
          code: "reference_ambiguous",
          options: [
            { id: 2, name: "Caferağa Mahallesi", districtName: "Kadıköy", level: "neighborhood" },
            { id: 3, name: "Fenerbahçe Mahallesi", districtName: "Kadıköy", level: "neighborhood" },
          ],
          metricKeys: [],
        },
      ],
      methodVersion: "preferences-v4",
    };

    const markup = renderScreen({ state: { status: "ready", result: ambiguousResult } });

    expect(markup).toContain("Plusieurs lieux correspondent");
    expect(markup).toContain("Caferağa Mahallesi");
    expect(markup).toContain("Fenerbahçe Mahallesi");
  });

  it("opens a named neighborhood without showing a match list", () => {
    const openResult: ChatTurnResult = {
      message: "J'ouvre Caferağa Mahallesi sur la carte.",
      matches: [],
      reference: null,
      coverage: emptyCoverage,
      actions: [
        {
          type: "openCard",
          code: "",
          options: [
            { id: 2, name: "Caferağa Mahallesi", districtName: "Kadıköy", level: "neighborhood" },
          ],
          metricKeys: [],
        },
      ],
      methodVersion: "preferences-v4",
    };

    const markup = renderScreen({ state: { status: "ready", result: openResult } });

    expect(markup).toContain("J&#x27;ouvre Caferağa Mahallesi");
    expect(markup).toContain("Voir sur la carte");
  });

  it("keeps the retry action when the assistant is unavailable", () => {
    const markup = renderScreen({
      state: { status: "error", code: "ai_unavailable", detail: null },
      lastMessage: "Un quartier calme",
    });

    expect(markup).toContain("indisponible");
    expect(markup).toContain("Réessayer");
    expect(markup).not.toContain("Essaie par exemple");
  });

  it("does not offer to retry a message that is out of scope", () => {
    const markup = renderScreen({
      state: { status: "error", code: "not_a_neighborhood_request", detail: null },
      lastMessage: "Quelle heure est-il ?",
    });

    expect(markup).toContain("ne décrit pas un quartier");
    expect(markup).not.toContain("Réessayer");
  });

  it("shows the current pipeline stage and a cancel action", () => {
    const markup = renderScreen({
      state: { status: "running", jobId: "job-1", stage: "matching" },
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
