import { apiRequest } from "../../api/api-client";
import { trendingResponseSchema, type TrendingResponse } from "./trending-schemas";

export async function listTrendingNeighborhoods(limit = 50): Promise<TrendingResponse> {
  const payload = await apiRequest({
    path: `/api/v1/trending?limit=${limit}`,
  });

  return trendingResponseSchema.parse(payload);
}
