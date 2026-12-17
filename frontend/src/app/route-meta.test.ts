import { describe, expect, it } from "vite-plus/test";
import "./locale-runtime";
import { documentMetaForPath } from "./route-meta";

describe("route document metadata", () => {
  it("gives public views their own indexable title and description", () => {
    const map = documentMetaForPath("/map");

    expect(map.title).toBe("Carte — Neighbourhood Explorer");
    expect(map.description).toContain("Colorie les quartiers");
    expect(map.indexable).toBe(true);
    expect(documentMetaForPath("/").indexable).toBe(true);
    expect(documentMetaForPath("/trending").title).toBe("Tendances — Neighbourhood Explorer");
  });

  it("marks account, favorites and admin pages as non-indexable", () => {
    for (const pathname of ["/login", "/signup", "/confirm-email", "/favorites", "/admin/users"]) {
      expect(documentMetaForPath(pathname).indexable).toBe(false);
    }

    expect(documentMetaForPath("/login").title).toBe("Se connecter — Neighbourhood Explorer");
    expect(documentMetaForPath("/signup").title).toBe("Créer un compte — Neighbourhood Explorer");
    expect(documentMetaForPath("/favorites").title).toBe("Favoris — Neighbourhood Explorer");
    expect(documentMetaForPath("/admin/users").title).toBe("Comptes — Neighbourhood Explorer");
  });

  it("uses the not-found metadata for unknown paths and tolerates trailing slashes", () => {
    const notFound = documentMetaForPath("/does-not-exist");

    expect(notFound.title).toBe("Cette page n'existe pas — Neighbourhood Explorer");
    expect(notFound.indexable).toBe(false);
    expect(documentMetaForPath("/map/").title).toBe("Carte — Neighbourhood Explorer");
  });
});
