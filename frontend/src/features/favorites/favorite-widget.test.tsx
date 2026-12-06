import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vite-plus/test";
import "../../app/locale-runtime";
import type { FavoriteItem } from "../../api/account-schemas";
import { FavoriteWidgetView } from "./favorite-widget";

const EMPTY_PROPS = {
  isLoading: false,
  items: [],
  removingId: null,
  errorMessage: null,
  onRemove: () => {},
  onShowOnMap: () => {},
} as const;

function renderWidget(signedIn: boolean, items: readonly FavoriteItem[] = []) {
  return renderToStaticMarkup(
    <FavoriteWidgetView {...EMPTY_PROPS} signedIn={signedIn} items={items} />,
  );
}

const SAVED_AREA: FavoriteItem = {
  targetType: "neighborhood",
  targetId: "40512",
  name: "Caferağa",
  district: "Kadıköy",
  createdAt: "2026-11-27T10:00:00+00:00",
};

describe("favorite widget", () => {
  it("renders nothing when the person is signed out", () => {
    expect(renderWidget(false)).toBe("");
  });

  it("shows the star button with an accessible label when signed in", () => {
    const markup = renderWidget(true);

    expect(markup).toContain('aria-label="Favoris"');
    expect(markup).toContain('aria-hidden="true"');
    expect(markup).toContain("lucide-star");
  });

  it("shows favorites in the panel without navigating to another page", () => {
    const markup = renderWidget(true, [SAVED_AREA]);

    expect(markup).toContain("Caferağa");
    expect(markup).toContain("Kadıköy");
    expect(markup).toContain("Voir sur la carte");
    expect(markup).toContain("Retirer");
    expect(markup).toContain("lucide-trash-2");
    expect(markup).not.toContain('href="/favorites"');
  });

  it("scrolls the panel so every saved area stays reachable", () => {
    const markup = renderWidget(true, [SAVED_AREA]);

    expect(markup).toContain("overflow-y-auto");
    expect(markup).toContain("max-h-");
  });

  it("shows an empty state when nothing is saved", () => {
    const markup = renderWidget(true);

    expect(markup).toContain("Aucun favori pour l&#x27;instant");
  });
});
