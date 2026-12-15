import { useEffect, useState, type ReactNode } from "react";
import { fbs, fbt, type TranslatedString } from "fbtee";
import {
  applyTheme,
  onSystemThemeChange,
  readCurrentTheme,
  readStoredTheme,
  type ThemeName,
} from "./theme";
import { AppearanceToggle } from "./appearance-toggle";
import { LanguageSwitcher } from "./language-switcher";
import { cn } from "../components/ui/cn";
import type { ViewName } from "./url-state";

type NavigationView = Exclude<ViewName, "home">;

const NAV_VIEWS: readonly NavigationView[] = ["chat", "map", "data", "trending"];

interface AppShellProps {
  view: ViewName;
  onNavigate: (view: ViewName) => void;
  favoritesSlot?: ReactNode;
  accountSlot?: ReactNode;
  chatAlert?: boolean;
  children: ReactNode;
}

function navigationLabel(view: NavigationView): TranslatedString {
  switch (view) {
    case "chat":
      return fbt("Chat", "Navigation label for the chat view");
    case "map":
      return fbt("Carte", "Navigation label for the map view");
    case "data":
      return fbt("Données", "Navigation label for the data view");
    case "trending":
      return fbt("Tendances", "Navigation label for the trending view");
  }
}

// Liens de texte, sans fond : la vue courante passe à l'encre pleine, l'accent reste
// réservé aux actions.
function NavLink({
  active,
  onClick,
  children,
}: {
  active: boolean;
  onClick: () => void;
  children: ReactNode;
}) {
  return (
    <button
      type="button"
      aria-current={active ? "page" : undefined}
      onClick={onClick}
      className={cn(
        "nav-link min-h-11 cursor-pointer rounded-md px-3 text-sm font-medium transition-colors duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent sm:min-h-9",
        active ? "bg-(--nav-active) text-text" : "text-text-secondary hover:text-text",
      )}
    >
      {children}
    </button>
  );
}

export function AppShell({
  view,
  onNavigate,
  favoritesSlot,
  accountSlot,
  chatAlert = false,
  children,
}: AppShellProps) {
  const [theme, setTheme] = useState<ThemeName>(readCurrentTheme);

  useEffect(
    () =>
      onSystemThemeChange((systemTheme) => {
        if (readStoredTheme() !== null) {
          return;
        }

        applyTheme(systemTheme, { persist: false });
        setTheme(systemTheme);
      }),
    [],
  );

  const changeTheme = (nextTheme: ThemeName) => {
    applyTheme(nextTheme);
    setTheme(nextTheme);
  };

  return (
    <div className="interface-enter flex min-h-screen flex-col text-text">
      <a
        href="#main"
        className="sr-only focus:not-sr-only focus:absolute focus:start-3 focus:top-3 focus:z-50 focus:rounded-lg focus:bg-surface focus:px-3 focus:py-2 focus:text-text"
      >
        <fbt desc="Skip link to the main content">Aller au contenu</fbt>
      </a>
      <header className="grain material-panel sticky top-0 z-30 shadow-[0_1px_0_var(--border-soft)]">
        <div className="mx-auto grid max-w-[76rem] grid-cols-[auto_minmax(0,1fr)] items-center gap-x-4 px-3 sm:px-6 lg:grid-cols-[auto_1fr_auto] lg:gap-x-6">
          <button
            type="button"
            className="col-start-1 row-start-1 flex min-h-14 cursor-pointer items-center gap-2.5 rounded-md text-start text-sm leading-tight font-semibold tracking-tight max-sm:max-w-36 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
            onClick={() => onNavigate("home")}
          >
            <img src="/favicon.svg" alt="" aria-hidden="true" className="size-6 shrink-0" />
            <fbt desc="Product name shown in the header">Neighbourhood Explorer</fbt>
          </button>
          <nav
            aria-label={fbs("Navigation principale", "Accessibility label for the main navigation")}
            className="col-span-2 col-start-1 row-start-2 -mt-1 flex items-center justify-center gap-0.5 pb-1.5 lg:col-span-1 lg:col-start-2 lg:row-start-1 lg:mt-0 lg:justify-start lg:pb-0"
          >
            {NAV_VIEWS.map((navigationView) => (
              <NavLink
                key={navigationView}
                active={navigationView === view}
                onClick={() => onNavigate(navigationView)}
              >
                {navigationLabel(navigationView)}
                {navigationView === "chat" && chatAlert && (
                  <>
                    <span
                      className="ms-2 inline-block size-2 rounded-full bg-action"
                      aria-hidden="true"
                    />
                    <span className="sr-only">
                      <fbt desc="Screen reader hint that a chat result is waiting">
                        Nouveau résultat disponible
                      </fbt>
                    </span>
                  </>
                )}
              </NavLink>
            ))}
          </nav>
          <div className="col-start-2 row-start-1 flex min-w-0 items-center justify-end gap-1 max-sm:gap-0 lg:col-start-3">
            {favoritesSlot}
            {accountSlot}
            <LanguageSwitcher />
            <AppearanceToggle theme={theme} onChange={changeTheme} />
          </div>
        </div>
      </header>
      <main id="main" tabIndex={-1} className="flex flex-1 flex-col">
        {children}
      </main>
    </div>
  );
}
