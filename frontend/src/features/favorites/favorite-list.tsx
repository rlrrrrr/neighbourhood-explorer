import { fbs } from "fbtee";
import { Trash2 } from "lucide-react";
import type { FavoriteItem } from "../../api/account-schemas";
import { Button } from "../../components/ui/button";

interface FavoriteListProps {
  items: readonly FavoriteItem[];
  removingId: string | null;
  onRemove: (targetId: string) => void;
  onShowOnMap: (targetId: string) => void;
}

export function FavoriteList({ items, removingId, onRemove, onShowOnMap }: FavoriteListProps) {
  return (
    <ul className="grid gap-3">
      {items.map((favorite) => (
        <li
          key={`${favorite.targetType}:${favorite.targetId}`}
          className="grain relative flex flex-wrap items-center gap-3 rounded-2xl bg-surface p-4 pe-12 shadow-elevated"
        >
          <div className="min-w-40 flex-1">
            <p className="font-semibold">{favorite.name ?? favorite.targetId}</p>
            {favorite.district && (
              <p className="text-xs text-text-secondary">{favorite.district}</p>
            )}
          </div>
          <Button
            variant="ghost"
            size="icon"
            aria-label={fbs("Retirer", "Remove favorite button")}
            title={fbs("Retirer", "Remove favorite button")}
            className="absolute end-1 top-1 text-text-secondary hover:text-action"
            disabled={removingId === favorite.targetId}
            onClick={() => onRemove(favorite.targetId)}
          >
            <Trash2 aria-hidden="true" className="size-4" />
          </Button>
          <Button variant="ghost" size="sm" onClick={() => onShowOnMap(favorite.targetId)}>
            <fbt desc="Button opening the map from a favorite row">Voir sur la carte</fbt>
          </Button>
        </li>
      ))}
    </ul>
  );
}
