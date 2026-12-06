import type { MetricDefinition } from "../metrics/metric-api-schema";

export const CONCEPT_METRIC_LIMIT = 6;

/* La page d'accueil n'en montre que quelques-unes : la métrique par défaut, puis une par
   catégorie, puis les suivantes dans l'ordre de l'API. */
export function pickConceptMetrics(
  metrics: readonly MetricDefinition[],
  defaultKey: string,
  limit: number = CONCEPT_METRIC_LIMIT,
): readonly MetricDefinition[] {
  const ordered = [
    ...metrics.filter((metric) => metric.key === defaultKey),
    ...metrics.filter((metric) => metric.key !== defaultKey),
  ];

  const categories = new Set<string>();
  const firstOfCategory: MetricDefinition[] = [];
  const others: MetricDefinition[] = [];

  for (const metric of ordered) {
    if (categories.has(metric.category)) {
      others.push(metric);
    } else {
      categories.add(metric.category);
      firstOfCategory.push(metric);
    }
  }

  return [...firstOfCategory, ...others].slice(0, limit);
}
