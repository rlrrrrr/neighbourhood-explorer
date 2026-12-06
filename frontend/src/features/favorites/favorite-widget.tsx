import type { ReactNode } from "react";
import { fbs } from "fbtee";
import { Star } from "lucide-react";
import { HeaderMenu } from "../../app/header-menu";
import type { FavoriteItem } from "../../api/account-schemas";
import { FavoriteList } from "./favorite-list";
import { useFavoritesState } from "./use-favorites-state";

interface FavoriteWidgetViewProps {
  signedIn: boolean;
  isLoading: boolean;
  items: readonly FavoriteItem[];
  removingId: string | null;
  errorMessage: ReactNode;
  onRemove: (targetId: string) => void;
  onShowOnMap: (targetId: string) => void;
}

export function FavoriteWidgetView({
  signedIn,
  isLoading,
  items,
  removingId,
  errorMessage,
  onRemove,
  onShowOnMap,
}: FavoriteWidgetViewProps) {
  if (!signedIn) {
    return null;
  }

  return (
    <HeaderMenu
      id="favorites-widget"
      menuLabel={fbs("Favoris", "Accessibility label of the header favorites button")}
      triggerLabel={fbs("Favoris", "Accessibility label of the header favorites button")}
      triggerSize="icon"
      // Sur petit écran, l'étoile n'est pas au bord : le panneau se cale sur la largeur de l'en-tête.
      panelClassName="max-h-[min(32rem,calc(100dvh-5rem))] w-[min(24rem,calc(100vw-2rem))] overflow-y-auto overscroll-contain max-md:fixed max-md:inset-x-4 max-md:top-14 max-md:w-auto"
      trigger={<Star aria-hidden="true" className="size-5" />}
    >
      {(close) => (
        <div className="grid gap-2 p-1">
          <p className="px-3 py-1 text-sm font-bold">
            <fbt desc="Title of the favorites screen">Favoris</fbt>
          </p>
          {errorMessage && (
            <p role="alert" className="px-3 text-xs font-semibold text-info">
              {errorMessage}
            </p>
          )}
          {isLoading && (
            <p aria-live="polite" className="px-3 py-2 text-sm text-text-secondary">
              <fbt desc="Loading message on the favorites screen">Chargement des favoris…</fbt>
            </p>
          )}
          {!isLoading && items.length === 0 && (
            <p className="px-3 py-2 text-sm text-text-secondary">
              <fbt desc="Empty state of the favorites screen">
                Aucun favori pour l'instant. Enregistre un quartier depuis le chat ou la carte.
              </fbt>
            </p>
          )}
          {!isLoading && items.length > 0 && (
            <FavoriteList
              items={items}
              removingId={removingId}
              onRemove={onRemove}
              onShowOnMap={(targetId) => {
                close();
                onShowOnMap(targetId);
              }}
            />
          )}
        </div>
      )}
    </HeaderMenu>
  );
}

export function FavoriteWidget() {
  const favorites = useFavoritesState();

  return <FavoriteWidgetView {...favorites} />;
}
