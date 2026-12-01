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
          className="grain flex flex-wrap items-center gap-3 rounded-2xl bg-surface p-4 shadow-elevated"
        >
          <div className="min-w-40 flex-1">
            <p className="font-semibold">{favorite.name ?? favorite.targetId}</p>
            {favorite.district && (
              <p className="text-xs text-text-secondary">{favorite.district}</p>
            )}
          </div>
          <Button
            variant="outline"
            size="sm"
            disabled={removingId === favorite.targetId}
            onClick={() => onRemove(favorite.targetId)}
          >
            {removingId === favorite.targetId ? (
              <fbt desc="Remove favorite button while the request is running">Retrait…</fbt>
            ) : (
              <fbt desc="Remove favorite button">Retirer</fbt>
            )}
          </Button>
          <Button variant="ghost" size="sm" onClick={() => onShowOnMap(favorite.targetId)}>
            <fbt desc="Button opening the map from a favorite row">Voir sur la carte</fbt>
          </Button>
        </li>
      ))}
    </ul>
  );
}
