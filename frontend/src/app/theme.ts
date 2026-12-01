export type ThemeName = "light" | "dark";

const DEFAULT_THEME: ThemeName = "light";

export function readCurrentTheme(): ThemeName {
  if (typeof document === "undefined") {
    return DEFAULT_THEME;
  }

  const value = document.documentElement.dataset.theme;

  return value !== undefined && isThemeName(value) ? value : DEFAULT_THEME;
}

const THEME_STORAGE_KEY = "theme:v1";

function isThemeName(value: string | null): value is ThemeName {
  return value === "light" || value === "dark";
}

export function readStoredTheme(): ThemeName {
  if (typeof window === "undefined") {
    return DEFAULT_THEME;
  }

  try {
    const stored = window.localStorage.getItem(THEME_STORAGE_KEY);

    return isThemeName(stored) ? stored : DEFAULT_THEME;
  } catch {
    // `localStorage` peut lever (navigation privée, stockage désactivé) : on retombe sur le thème par défaut.
    return DEFAULT_THEME;
  }
}

export function applyStoredTheme(): ThemeName {
  const theme = readStoredTheme();
  document.documentElement.dataset.theme = theme;

  return theme;
}

export function applyTheme(theme: ThemeName): void {
  const root = document.documentElement;
  root.classList.add("theme-switching");
  root.dataset.theme = theme;

  try {
    window.localStorage.setItem(THEME_STORAGE_KEY, theme);
  } catch {
    // Même raison : le thème s'applique quand même pour la session en cours.
  }

  window.requestAnimationFrame(() => {
    window.requestAnimationFrame(() => {
      root.classList.remove("theme-switching");
    });
  });
}
