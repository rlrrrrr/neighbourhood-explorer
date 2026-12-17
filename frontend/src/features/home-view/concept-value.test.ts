import { setupLocaleContext } from "fbtee";
import { describe, expect, it } from "vite-plus/test";
import { AVAILABLE_LANGUAGES, SOURCE_LANGUAGE, loadLocale } from "../../app/locale-runtime";
import type { MetricDefinition } from "../metrics/metric-api-schema";
import { formatNeighborhoodValue } from "./concept-value";

const METRIC = { unit: "/km²", displayPrecision: 1 } as MetricDefinition;

setupLocaleContext({
  availableLanguages: AVAILABLE_LANGUAGES,
  clientLocales: [SOURCE_LANGUAGE],
  sourceLocale: SOURCE_LANGUAGE,
  loadLocale,
});

const NEIGHBORHOOD = { id: 1, name: "Quartier", districtName: "District", qualityFlag: null };

describe("formatNeighborhoodValue", () => {
  it("shows the raw value at the metric precision, with its unit", () => {
    const properties = { ...NEIGHBORHOOD, raw: 8.237, normalized: 0.5 };

    expect(formatNeighborhoodValue({ properties, metric: METRIC, locale: "fr-FR" })).toBe(
      "8,2 /km²",
    );
  });

  it("never turns a missing value into zero", () => {
    const properties = { ...NEIGHBORHOOD, raw: null, normalized: null };

    expect(formatNeighborhoodValue({ properties, metric: METRIC, locale: "fr-FR" })).toBe(
      "Valeur indisponible",
    );
  });
});
