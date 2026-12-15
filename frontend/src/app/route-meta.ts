import { useEffect } from "react";
import { fbt, useLocaleContext, type TranslatedString } from "fbtee";
import { entryTitle } from "../features/home-view/entry-copy";
import { viewPath } from "./url-state";

const AUTH_PAGE_PATHS = {
  login: "/login",
  signup: "/signup",
  "confirm-email": "/confirm-email",
  favorites: "/favorites",
  "admin-users": "/admin/users",
} as const;

type AuthPageName = keyof typeof AUTH_PAGE_PATHS;

type RouteMetaKey = "home" | "chat" | "map" | "data" | "trending" | AuthPageName | "not-found";

interface PageMeta {
  title: () => TranslatedString;
  description: () => TranslatedString;
  indexable: boolean;
}

const PAGE_META: Readonly<Record<RouteMetaKey, PageMeta>> = {
  home: {
    title: () => fbt("Accueil", "Browser tab title of the home page"),
    description: () =>
      fbt(
        "Explore les quartiers avec une carte, des critères et des données ouvertes.",
        "Meta description of the home page",
      ),
    indexable: true,
  },
  chat: {
    title: () => entryTitle("chat"),
    description: () =>
      fbt(
        "Décris le quartier que tu cherches et obtiens des pistes expliquées.",
        "Meta description of the chat view",
      ),
    indexable: true,
  },
  map: {
    title: () => entryTitle("map"),
    description: () =>
      fbt(
        "Colorie les quartiers selon une métrique et compare-les sur la carte.",
        "Meta description of the map view",
      ),
    indexable: true,
  },
  data: {
    title: () => entryTitle("data"),
    description: () =>
      fbt(
        "Parcours les valeurs brutes, les unités et les sources des quartiers.",
        "Meta description of the data view",
      ),
    indexable: true,
  },
  trending: {
    title: () => fbt("Tendances", "Browser tab title of the trending page"),
    description: () =>
      fbt(
        "Découvre les quartiers les mieux notés selon les avis de la communauté.",
        "Meta description of the trending view",
      ),
    indexable: true,
  },
  login: {
    title: () => fbt("Se connecter", "Title of the login page"),
    description: () =>
      fbt(
        "Retrouve tes favoris. La carte, le chat et les données restent utilisables sans compte.",
        "Subtitle of the login page",
      ),
    indexable: false,
  },
  signup: {
    title: () => fbt("Créer un compte", "Title of the registration page"),
    description: () =>
      fbt(
        "Un compte sync tes favoris entre tes appareils. La carte reste accessible sans compte.",
        "Subtitle of the registration page",
      ),
    indexable: false,
  },
  "confirm-email": {
    title: () => fbt("Confirmation de l'adresse", "Title of the email confirmation page"),
    description: () =>
      fbt(
        "Ton compte est actif. Tu peux maintenant te connecter et retrouver tes favoris.",
        "Message shown when the email confirmation succeeded",
      ),
    indexable: false,
  },
  favorites: {
    title: () => fbt("Favoris", "Title of the favorites screen"),
    description: () =>
      fbt(
        "Les quartiers que tu as enregistrés. Ils te suivent d'un appareil à l'autre après connexion.",
        "Subtitle of the favorites screen",
      ),
    indexable: false,
  },
  "admin-users": {
    title: () => fbt("Comptes", "Title of the admin accounts screen"),
    description: () =>
      fbt(
        "Les comptes enregistrés dans la base partagée. Retirer un compte supprime son profil et ses favoris.",
        "Subtitle of the admin accounts screen",
      ),
    indexable: false,
  },
  "not-found": {
    title: () =>
      fbt("Cette page n'existe pas", "Title of the page shown when the URL matches no view"),
    description: () =>
      fbt(
        "Choisis une vue dans la barre de navigation.",
        "Hint shown under the title of the unknown page",
      ),
    indexable: false,
  },
};

function normalizedPathname(pathname: string): string {
  return pathname.length > 1 ? pathname.replace(/\/+$/, "") : pathname;
}

function routeMetaKeyForPath(pathname: string): RouteMetaKey {
  const normalized = normalizedPathname(pathname);

  switch (normalized) {
    case viewPath("home"):
      return "home";
    case viewPath("chat"):
      return "chat";
    case viewPath("map"):
      return "map";
    case viewPath("data"):
      return "data";
    case viewPath("trending"):
      return "trending";
  }

  for (const [key, path] of Object.entries(AUTH_PAGE_PATHS) as Array<[AuthPageName, string]>) {
    if (normalized === path) {
      return key;
    }
  }

  return "not-found";
}

export interface RouteDocumentMeta {
  title: string;
  description: string;
  indexable: boolean;
}

export function documentMetaForPath(pathname: string): RouteDocumentMeta {
  const page = PAGE_META[routeMetaKeyForPath(pathname)];

  return {
    title: `${page.title()} — Neighbourhood Explorer`,
    description: page.description(),
    indexable: page.indexable,
  };
}

export function useDocumentMeta(pathname: string): void {
  const { locale } = useLocaleContext();

  useEffect(() => {
    const meta = documentMetaForPath(pathname);
    document.title = meta.title;
    setMeta("name", "description", meta.description);
    setMeta("property", "og:title", meta.title);
    setMeta("property", "og:description", meta.description);
    setMeta("name", "twitter:title", meta.title);
    setMeta("name", "twitter:description", meta.description);

    if (meta.indexable) {
      const url = `${window.location.origin}${window.location.pathname}`;
      setLink("canonical", url);
      setMeta("property", "og:url", url);
      setMeta("property", "og:image", `${window.location.origin}/assets/istanbul-arch.webp`);
      removeMeta("name", "robots");
    } else {
      setMeta("name", "robots", "noindex, nofollow");
      removeLink("canonical");
      removeMeta("property", "og:url");
      removeMeta("property", "og:image");
    }
  }, [pathname, locale]);
}

function findMeta(attribute: "name" | "property", key: string): HTMLMetaElement | null {
  return document.head.querySelector<HTMLMetaElement>(`meta[${attribute}="${key}"]`);
}

function setMeta(attribute: "name" | "property", key: string, content: string) {
  let meta = findMeta(attribute, key);

  if (!meta) {
    meta = document.createElement("meta");
    meta.setAttribute(attribute, key);
    document.head.append(meta);
  }

  meta.content = content;
}

function removeMeta(attribute: "name" | "property", key: string) {
  findMeta(attribute, key)?.remove();
}

function setLink(rel: string, href: string) {
  let link = document.head.querySelector<HTMLLinkElement>(`link[rel="${rel}"]`);

  if (!link) {
    link = document.createElement("link");
    link.rel = rel;
    document.head.append(link);
  }

  link.href = href;
}

function removeLink(rel: string) {
  document.head.querySelector<HTMLLinkElement>(`link[rel="${rel}"]`)?.remove();
}
