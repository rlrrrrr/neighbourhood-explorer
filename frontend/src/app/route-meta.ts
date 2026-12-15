import { useEffect } from "react";
import { fbt, type TranslatedString } from "fbtee";
import { entryTitle } from "../features/home-view/entry-copy";
import type { ViewName } from "./url-state";

const PAGE_TITLES: Readonly<Record<ViewName, () => TranslatedString>> = {
  home: () => fbt("Accueil", "Browser tab title of the home page"),
  chat: () => entryTitle("chat"),
  map: () => entryTitle("map"),
  data: () => entryTitle("data"),
  trending: () => fbt("Tendances", "Browser tab title of the trending page"),
};

const PAGE_DESCRIPTIONS: Readonly<Record<ViewName, () => TranslatedString>> = {
  home: () =>
    fbt(
      "Explore les quartiers avec une carte, des critères et des données ouvertes.",
      "Meta description of the home page",
    ),
  chat: () =>
    fbt(
      "Décris le quartier que tu cherches et obtiens des pistes expliquées.",
      "Meta description of the chat view",
    ),
  map: () =>
    fbt(
      "Colorie les quartiers selon une métrique et compare-les sur la carte.",
      "Meta description of the map view",
    ),
  data: () =>
    fbt(
      "Parcours les valeurs brutes, les unités et les sources des quartiers.",
      "Meta description of the data view",
    ),
  trending: () =>
    fbt(
      "Découvre les quartiers les mieux notés selon les avis de la communauté.",
      "Meta description of the trending view",
    ),
};

export function useDocumentMeta(view: ViewName): void {
  useEffect(() => {
    const title = `${PAGE_TITLES[view]()} — Neighbourhood Explorer`;
    const description = PAGE_DESCRIPTIONS[view]();
    document.title = title;

    let descriptionMeta = document.querySelector<HTMLMetaElement>('meta[name="description"]');

    if (!descriptionMeta) {
      descriptionMeta = document.createElement("meta");
      descriptionMeta.name = "description";
      document.head.append(descriptionMeta);
    }

    descriptionMeta.content = description;
    setMetaProperty("og:title", title);
    setMetaProperty("og:description", description);

    let canonical = document.querySelector<HTMLLinkElement>('link[rel="canonical"]');

    if (!canonical) {
      canonical = document.createElement("link");
      canonical.rel = "canonical";
      document.head.append(canonical);
    }

    canonical.href = `${window.location.origin}${window.location.pathname}`;
  }, [view]);
}

function setMetaProperty(property: string, content: string) {
  let meta = document.querySelector<HTMLMetaElement>(`meta[property="${property}"]`);

  if (!meta) {
    meta = document.createElement("meta");
    meta.setAttribute("property", property);
    document.head.append(meta);
  }

  meta.content = content;
}
