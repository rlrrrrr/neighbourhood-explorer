import { renderToStaticMarkup } from "react-dom/server";
import { QueryClientProvider } from "@tanstack/react-query";
import { describe, expect, it } from "vite-plus/test";
import "../../app/locale-runtime";
import type { AccountSession, FavoriteItem } from "../../api/account-schemas";
import { createQueryClient } from "../../app/query-client";
import { accountQueryKeys } from "../accounts/account-queries";
import { SaveNeighborhoodButton } from "./favorite-button";

const SESSION: AccountSession = {
  userId: "user-1",
  email: "member@example.com",
  displayName: "Member",
  locale: "fr",
  isDemo: false,
  isAdmin: false,
};

function renderButton(targetId: string, favorites: readonly FavoriteItem[]) {
  const queryClient = createQueryClient();
  queryClient.setQueryData(accountQueryKeys.session, SESSION);
  queryClient.setQueryData(accountQueryKeys.favorites, favorites);

  return renderToStaticMarkup(
    <QueryClientProvider client={queryClient}>
      <SaveNeighborhoodButton targetId={targetId} />
    </QueryClientProvider>,
  );
}

function favorite(targetId: string): FavoriteItem {
  return {
    targetType: "neighborhood",
    targetId,
    name: "Caferağa",
    district: "Kadıköy",
    createdAt: "2026-11-27T10:00:00.000Z",
  };
}

describe("save neighborhood button", () => {
  it("shows the selected area as saved when its id is in remote favorites", () => {
    const markup = renderButton("40512", [favorite("40512")]);

    expect(markup).toContain('aria-pressed="true"');
    expect(markup).toContain("Enregistré");
  });

  it("offers to save a selected area that is not a favorite yet", () => {
    const markup = renderButton("40512", [favorite("40275")]);

    expect(markup).toContain('aria-pressed="false"');
    expect(markup).toContain("Enregistrer");
  });
});
