import { useCallback } from "react";
import { useQuery } from "@tanstack/react-query";
import { ApiRequestError, getApiJson } from "./api-json";
import { metricsResponseSchema, type MetricDefinition } from "./metric-api-schema";

export type MetricDefinitionsState =
  | { status: "loading" }
  | { status: "error"; code: string }
  | { status: "ready"; definitions: readonly MetricDefinition[] };

export function useMetricDefinitions(): {
  state: MetricDefinitionsState;
  reload: () => void;
} {
  const query = useQuery({
    queryKey: ["metric-definitions"],
    queryFn: ({ signal }) =>
      getApiJson({ path: "/api/v1/metrics", schema: metricsResponseSchema, signal }),
    staleTime: Infinity,
  });

  const { refetch } = query;

  const reload = useCallback(() => {
    void refetch();
  }, [refetch]);

  if (query.status === "pending") {
    return { state: { status: "loading" }, reload };
  }

  if (query.status === "error") {
    return {
      state: {
        status: "error",
        code: query.error instanceof ApiRequestError ? query.error.code : "network_error",
      },
      reload,
    };
  }

  return { state: { status: "ready", definitions: query.data.metrics }, reload };
}
