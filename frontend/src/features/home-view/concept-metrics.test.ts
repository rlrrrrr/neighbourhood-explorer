import { describe, expect, it } from "vite-plus/test";
import type { MetricDefinition } from "../metrics/metric-api-schema";
import { pickConceptMetrics } from "./concept-metrics";

function metric(key: string, category: string): MetricDefinition {
  return { key, category } as MetricDefinition;
}

const METRICS = [
  metric("cafes", "Lifestyle"),
  metric("bars", "Lifestyle"),
  metric("population_density", "People"),
  metric("green_cover", "Environment"),
];

describe("pickConceptMetrics", () => {
  it("starts with the default metric, then covers each category", () => {
    const keys = pickConceptMetrics(METRICS, "population_density", 3).map((item) => item.key);

    expect(keys).toEqual(["population_density", "cafes", "green_cover"]);
  });

  it("completes with the remaining metrics up to the limit", () => {
    expect(pickConceptMetrics(METRICS, "population_density", 10)).toHaveLength(4);
  });
});
