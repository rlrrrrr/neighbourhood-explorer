import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vite-plus/test";
import "../../app/locale-runtime";
import { TrendingPage } from "./trending-page";

describe("TrendingPage", () => {
  it("renders the trending heading and loading status", () => {
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    });

    const markup = renderToStaticMarkup(
      <QueryClientProvider client={queryClient}>
        <TrendingPage onShowOnMap={() => {}} />
      </QueryClientProvider>,
    );

    expect(markup).toContain("Quartiers tendances");
    expect(markup).toContain("Chargement des tendances");
  });
});
