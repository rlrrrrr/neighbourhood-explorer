export type ThemeName = "light" | "dark";

const DEFAULT_THEME: ThemeName = "light";
const DARK_SCHEME_QUERY = "(prefers-color-scheme: dark)";

const THEME_COLORS: Readonly<Record<ThemeName, string>> = {
  light: "#f8f4ea",
  dark: "#0c0807",
};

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

export function readStoredTheme(): ThemeName | null {
  if (typeof window === "undefined") {
    return null;
  }

  try {
    const stored = window.localStorage.getItem(THEME_STORAGE_KEY);

    return isThemeName(stored) ? stored : null;
  } catch {
    // `localStorage` peut lever (navigation privée, stockage désactivé) : on retombe sur le thème système.
    return null;
  }
}

export function readSystemTheme(): ThemeName {
  if (typeof matchMedia !== "function") {
    return DEFAULT_THEME;
  }

  return matchMedia(DARK_SCHEME_QUERY).matches ? "dark" : DEFAULT_THEME;
}

export function resolveTheme(): ThemeName {
  return readStoredTheme() ?? readSystemTheme();
}

function writeTheme(theme: ThemeName): void {
  document.documentElement.dataset.theme = theme;
  document
    .querySelector<HTMLMetaElement>('meta[name="theme-color"]')
    ?.setAttribute("content", THEME_COLORS[theme]);
}

export function applyInitialTheme(): ThemeName {
  const theme = resolveTheme();
  writeTheme(theme);

  return theme;
}

export function onSystemThemeChange(listener: (theme: ThemeName) => void): () => void {
  if (typeof matchMedia !== "function") {
    return () => {};
  }

  const query = matchMedia(DARK_SCHEME_QUERY);
  const handleChange = () => listener(query.matches ? "dark" : DEFAULT_THEME);

  query.addEventListener("change", handleChange);

  return () => query.removeEventListener("change", handleChange);
}

export function applyTheme(theme: ThemeName, { persist = true }: { persist?: boolean } = {}): void {
  const root = document.documentElement;
  root.classList.add("theme-switching");
  writeTheme(theme);

  if (persist) {
    try {
      window.localStorage.setItem(THEME_STORAGE_KEY, theme);
    } catch {
      // Même raison : le thème s'applique quand même pour la session en cours.
    }
  }

  window.requestAnimationFrame(() => {
    window.requestAnimationFrame(() => {
      root.classList.remove("theme-switching");
    });
  });
}
