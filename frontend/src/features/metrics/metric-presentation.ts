import { fbt, type TranslatedString } from "fbtee";
import type { MetricDefinition, MetricValue } from "./metric-api-schema";

type QualityFlag = MetricValue["qualityFlag"];

const KNOWN_UNITS: Readonly<Record<string, () => TranslatedString>> = {
  "people/km²": () =>
    fbt("habitants/km²", "Unit of population density, people per square kilometre"),
  "USD/m²": () => fbt("USD/m²", "Unit of sale price per square metre in US dollars"),
};

const KNOWN_CATEGORIES: Readonly<Record<string, () => TranslatedString>> = {
  Lifestyle: () => fbt("Vie locale", "Metric category: shops, cafés, culture and nightlife"),
  Education: () => fbt("Éducation", "Metric category: schools and education"),
  Environment: () => fbt("Environnement", "Metric category: greenery and environment"),
  Health: () => fbt("Santé", "Metric category: healthcare"),
  Urban: () => fbt("Forme urbaine", "Metric category: urban form and land use"),
  People: () => fbt("Population", "Metric category: population"),
  Mobility: () => fbt("Mobilité", "Metric category: transport and walkability"),
  Housing: () => fbt("Logement", "Metric category: housing and prices"),
};

export function localizedUnit(unit: string): string {
  return KNOWN_UNITS[unit]?.() ?? unit;
}

export function localizedCategory(category: string): string {
  return KNOWN_CATEGORIES[category]?.() ?? category;
}

const HOUSING_PRICE_METRIC_KEY = "housing_price_per_m2";

const housingPriceSourceLabels = {
  name: () => fbt("Prix immobiliers", "UI-only source name of the housing price metric"),
  organization: () =>
    fbt("Données ouvertes", "UI-only source organization of the housing price metric"),
  license: () =>
    fbt("Autorisation explicite du 29/11/2026", "UI-only licence of the housing price metric"),
  attribution: () =>
    fbt(
      "Prix de vente estimés au m² par mahalle, septembre 2026",
      "UI-only attribution of the housing price metric",
    ),
  methodology: () =>
    fbt(
      "Prix de vente au m² par mahalle, période 2026-09, appariés aux mahalles OSM.",
      "UI-only methodology of the housing price metric",
    ),
  link: () => fbt("Voir la source", "UI-only link label of the housing price metric"),
};

export type SourceField = keyof typeof housingPriceSourceLabels;

export function displaySourceField({
  metricKey,
  field,
  value,
}: {
  metricKey: string;
  field: SourceField;
  value: string;
}): string {
  return metricKey === HOUSING_PRICE_METRIC_KEY ? housingPriceSourceLabels[field]() : value;
}

export function displaySourceLink({ metricKey, url }: { metricKey: string; url: string }): string {
  return metricKey === HOUSING_PRICE_METRIC_KEY ? housingPriceSourceLabels.link() : url;
}

export function localizedMetricName(metric: MetricDefinition, locale: string): string {
  return localizedMetricTranslation(metric, locale)?.name ?? metric.key;
}

export function localizedMetricSubject(metric: MetricDefinition, locale: string): string {
  return localizedMetricTranslation(metric, locale)?.subject ?? localizedMetricName(metric, locale);
}

function localizedMetricTranslation(metric: MetricDefinition, locale: string) {
  return (
    metric.translations.find((candidate) => candidate.locale === locale) ??
    metric.translations.find((candidate) => candidate.locale === "fr") ??
    metric.translations[0]
  );
}

export function formatMetricValue({
  value,
  locale,
  maximumFractionDigits,
}: {
  value: number;
  locale: string;
  maximumFractionDigits: number;
}): string {
  const formatter = new Intl.NumberFormat(locale, { maximumFractionDigits });
  const roundingThreshold = 10 ** -maximumFractionDigits;

  if (value > 0 && value < roundingThreshold / 2) {
    return `< ${formatter.format(roundingThreshold)}`;
  }

  return formatter.format(value);
}

export function shortLicense(license: string): string {
  return license.split(/\s+[—–-]\s+/)[0].trim();
}

export function metricQualityLabel(flag: QualityFlag): TranslatedString {
  switch (flag) {
    case "inherited":
      return fbt("Valeur du district", "Quality label for a value inherited from the district");
    case "estimated":
      return fbt("Estimation", "Quality label for an estimated value");
    case "stale":
      return fbt("Donnée ancienne", "Quality label for a stale value");
    case "low_coverage":
      return fbt("Couverture faible", "Quality label for a value with low coverage");
    case "ok":
      return fbt("Mesure", "Quality label for an observed value");
  }
}
