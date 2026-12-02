import { useState, type ReactNode } from "react";
import { fbs, fbt, type TranslatedString } from "fbtee";
import { applyTheme, readCurrentTheme, type ThemeName } from "./theme";
import { AppearanceToggle } from "./appearance-toggle";
import { LanguageSwitcher } from "./language-switcher";
import { Button } from "../components/ui/button";
import { cn } from "../components/ui/cn";
import type { ViewName } from "./url-state";

type NavigationView = Exclude<ViewName, "home">;

const NAV_VIEWS: readonly NavigationView[] = ["chat", "map", "data"];

interface AppShellProps {
  view: ViewName;
  onNavigate: (view: ViewName) => void;
  favoritesSlot?: ReactNode;
  accountSlot?: ReactNode;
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
  }
}

export function AppShell({
  view,
  onNavigate,
  favoritesSlot,
  accountSlot,
  children,
}: AppShellProps) {
  const [theme, setTheme] = useState<ThemeName>(readCurrentTheme);

  // Sur l'accueil, la barre flotte sur la photo ; ailleurs elle reste dans le flux.
  const floating = view === "home";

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
      <header
        className={cn(
          "pointer-events-none top-0 z-30 px-3 pt-3 sm:px-6",
          floating ? "fixed inset-x-0" : "sticky pb-3",
        )}
      >
        <div className="grain material-panel pointer-events-auto mx-auto grid max-w-[76rem] grid-cols-[auto_minmax(0,1fr)] items-center gap-x-2 gap-y-2 rounded-[1.75rem] border border-(--border-soft) px-3 py-2 shadow-elevated sm:px-5 lg:grid-cols-[auto_1fr_auto] lg:gap-4">
          <button
            type="button"
            className="col-start-1 row-start-1 flex min-h-11 cursor-pointer items-center text-start text-sm leading-tight font-extrabold tracking-tight max-sm:w-min focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent sm:min-h-9"
            onClick={() => onNavigate("home")}
          >
            <fbt desc="Product name shown in the header">Neighbourhood Explorer</fbt>
          </button>
          <nav
            aria-label={fbs("Navigation principale", "Accessibility label for the main navigation")}
            className="nav-pill col-span-2 col-start-1 row-start-2 flex justify-center gap-1 justify-self-center rounded-full p-1 lg:col-span-1 lg:col-start-2 lg:row-start-1"
          >
            {NAV_VIEWS.map((navigationView) => (
              <Button
                key={navigationView}
                variant={navigationView === view ? "primary" : "ghost"}
                size="sm"
                aria-current={navigationView === view ? "page" : undefined}
                onClick={() => onNavigate(navigationView)}
              >
                {navigationLabel(navigationView)}
              </Button>
            ))}
          </nav>
          <div className="col-start-2 row-start-1 flex min-w-0 flex-wrap items-center justify-end gap-1 max-sm:gap-0 sm:flex-nowrap lg:col-start-3">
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
