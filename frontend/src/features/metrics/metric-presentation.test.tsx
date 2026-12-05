import { renderToStaticMarkup } from "react-dom/server";
import { setupLocaleContext } from "fbtee";
import { describe, expect, it } from "vite-plus/test";
import { AVAILABLE_LANGUAGES, SOURCE_LANGUAGE, loadLocale } from "../../app/locale-runtime";
import {
  displaySourceField,
  displaySourceLink,
  localizedCategory,
  localizedUnit,
  formatMetricValue,
} from "./metric-presentation";

async function renderLocalized({
  value,
  localize,
  clientLocale,
}: {
  value: string;
  localize: (value: string) => string;
  clientLocale: string;
}) {
  const { preloadLocale } = setupLocaleContext({
    availableLanguages: AVAILABLE_LANGUAGES,
    clientLocales: [clientLocale],
    sourceLocale: SOURCE_LANGUAGE,
    loadLocale,
  });

  await preloadLocale();

  function Label() {
    return <span>{localize(value)}</span>;
  }

  return renderToStaticMarkup(<Label />);
}

function renderUnit({ unit, clientLocale }: { unit: string; clientLocale: string }) {
  return renderLocalized({ value: unit, localize: localizedUnit, clientLocale });
}

describe("localized unit", () => {
  it("renders the French source unit", async () => {
    expect(await renderUnit({ unit: "people/km²", clientLocale: "fr" })).toContain("habitants/km²");
  });

  it("renders the English unit", async () => {
    expect(await renderUnit({ unit: "people/km²", clientLocale: "en" })).toContain("people/km²");
  });

  it("renders the Turkish unit", async () => {
    expect(await renderUnit({ unit: "people/km²", clientLocale: "tr" })).toContain("kişi/km²");
  });

  it("renders the Arabic unit", async () => {
    expect(await renderUnit({ unit: "people/km²", clientLocale: "ar" })).toContain("نسمة/كم²");
  });

  it("keeps an unknown unit unchanged", () => {
    expect(localizedUnit("cafés/km²")).toBe("cafés/km²");
  });

  it("renders the sale price unit", async () => {
    expect(await renderUnit({ unit: "USD/m²", clientLocale: "en" })).toContain("USD/m²");
  });
});

describe("localized category", () => {
  it("renders the French housing category", async () => {
    expect(
      await renderLocalized({
        value: "Housing",
        localize: localizedCategory,
        clientLocale: "fr",
      }),
    ).toContain("Logement");
  });

  it("renders the English housing category", async () => {
    expect(
      await renderLocalized({
        value: "Housing",
        localize: localizedCategory,
        clientLocale: "en",
      }),
    ).toContain("Housing");
  });

  it("keeps an unknown category unchanged", () => {
    expect(localizedCategory("Unknown")).toBe("Unknown");
  });
});

describe("source presentation", () => {
  it("replaces the housing price source fields with generic UI labels", () => {
    const source = displaySourceField({
      metricKey: "housing_price_per_m2",
      field: "organization",
      value: "Endeksa Teknoloji A.Ş.",
    });

    const link = displaySourceLink({
      metricKey: "housing_price_per_m2",
      url: "https://www.endeksa.com/",
    });

    expect(source).not.toContain("Endeksa");
    expect(link).not.toContain("endeksa");
  });

  it("keeps the source fields of every other metric unchanged", () => {
    expect(
      displaySourceField({
        metricKey: "greenery",
        field: "organization",
        value: "ESA WorldCover consortium",
      }),
    ).toBe("ESA WorldCover consortium");
    expect(
      displaySourceLink({ metricKey: "greenery", url: "https://esa.example/worldcover" }),
    ).toBe("https://esa.example/worldcover");
  });
});

describe("metric value formatting", () => {
  it("rounds to the metric display precision", () => {
    expect(formatMetricValue({ value: 8.237491, locale: "fr", maximumFractionDigits: 1 })).toBe(
      "8,2",
    );
  });

  it("never renders a positive value as zero", () => {
    expect(formatMetricValue({ value: 0.0284, locale: "fr", maximumFractionDigits: 1 })).toBe(
      "< 0,1",
    );
  });

  it("keeps an exact zero as zero", () => {
    expect(formatMetricValue({ value: 0, locale: "fr", maximumFractionDigits: 1 })).toBe("0");
  });
});
