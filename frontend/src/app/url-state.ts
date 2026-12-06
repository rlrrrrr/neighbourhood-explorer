import * as z from "zod";
import type { TableSort } from "../features/data-view/table-sort";
import { isMetricKey, MAX_METRIC_KEY_LENGTH, type Criteria } from "../features/criteria/criteria";
import { decodeCriteria, encodeCriteria } from "../features/criteria/criteria-url";

export type ViewName = "home" | "chat" | "map" | "data" | "trending";

export type UrlSearch = {
  neighborhood?: number;
  criteria?: string;
  sort?: string;
  order?: "asc" | "desc";
};

const VIEW_PATHS = {
  home: "/",
  chat: "/chat",
  map: "/map",
  data: "/data",
  trending: "/trending",
} as const satisfies Record<ViewName, string>;

export type ViewPath = (typeof VIEW_PATHS)[ViewName];

const MAX_NEIGHBORHOOD_ID_LENGTH = 10;

const QUERY_PARAMETER_NAMES = [
  "neighborhood",
  "criteria",
  "sort",
  "order",
] as const satisfies ReadonlyArray<keyof UrlSearch>;

function boundedTextSchema(maxLength: number) {
  return z.string().trim().min(1).max(maxLength);
}

const neighborhoodIdSchema = z.union([
  z.int().positive(),
  z
    .string()
    .trim()
    .max(MAX_NEIGHBORHOOD_ID_LENGTH)
    .regex(/^\d+$/)
    .transform(Number)
    .refine((id) => Number.isSafeInteger(id) && id > 0),
]);

function readBoundedText(value: unknown, maxLength: number): string | undefined {
  const parsed = boundedTextSchema(maxLength).safeParse(value);

  return parsed.success ? parsed.data : undefined;
}

function readNeighborhoodId(value: unknown): number | undefined {
  const parsed = neighborhoodIdSchema.safeParse(value);

  return parsed.success ? parsed.data : undefined;
}

export function viewPath(view: ViewName): ViewPath {
  return VIEW_PATHS[view];
}

export function parseSearchString(searchString: string): Record<string, unknown> {
  return Object.fromEntries(new URLSearchParams(searchString.replace(/^\?/, "")));
}

function encodeQueryValue(value: string): string {
  return encodeURIComponent(value).replaceAll("%3A", ":").replaceAll("%2C", ",");
}

export function stringifySearchObject(search: UrlSearch): string {
  const parameters = QUERY_PARAMETER_NAMES.flatMap((name) => {
    const value = search[name];

    return value === undefined ? [] : [`${name}=${encodeQueryValue(String(value))}`];
  });

  return parameters.length === 0 ? "" : `?${parameters.join("&")}`;
}

export function viewForPath(pathname: string): ViewName {
  const entry = (Object.entries(VIEW_PATHS) as Array<[ViewName, ViewPath]>).find(
    ([, path]) => path === pathname,
  );

  return entry ? entry[0] : "home";
}

export function validateSearch(search: Record<string, unknown>): UrlSearch {
  const result: UrlSearch = {};
  const neighborhood = readNeighborhoodId(search.neighborhood);

  if (neighborhood !== undefined) {
    result.neighborhood = neighborhood;
  }

  const criteria = encodeCriteria(decodeCriteria(search.criteria));

  if (criteria) {
    result.criteria = criteria;
  }

  const sort = readBoundedText(search.sort, MAX_METRIC_KEY_LENGTH);

  if (sort && isMetricKey(sort)) {
    result.sort = sort;
    result.order = search.order === "desc" ? "desc" : "asc";
  }

  return result;
}

export function criteriaFromSearch(search: UrlSearch): Criteria {
  return decodeCriteria(search.criteria);
}

export function searchWithCriteria(search: UrlSearch, criteria: Criteria): UrlSearch {
  return { ...search, criteria: encodeCriteria(criteria) };
}

export function tableSortFromSearch(search: UrlSearch): TableSort | null {
  if (!search.sort) {
    return null;
  }

  return { key: search.sort, direction: search.order === "desc" ? "descending" : "ascending" };
}

export function searchWithTableSort(search: UrlSearch, tableSort: TableSort | null): UrlSearch {
  return {
    ...search,
    sort: tableSort?.key,
    order: tableSort ? (tableSort.direction === "descending" ? "desc" : "asc") : undefined,
  };
}

export function searchWithNeighborhood(
  search: UrlSearch,
  neighborhoodId: number | null,
): UrlSearch {
  return { ...search, neighborhood: neighborhoodId ?? undefined };
}
