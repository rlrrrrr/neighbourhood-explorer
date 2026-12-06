import { useNavigate } from "@tanstack/react-router";
import { accountActionResultFromError } from "../accounts/account-action-result";
import { accountErrorMessage } from "../accounts/account-error-message";
import { useFavorites, useRemoveFavoriteMutation, useSession } from "../accounts/account-queries";
import { searchWithNeighborhood } from "../../app/url-state";
import { neighborhoodIdFromFavoriteTarget } from "./favorite-map-target";

export function useFavoritesState() {
  const navigate = useNavigate();
  const sessionQuery = useSession();
  const session = sessionQuery.data ?? null;
  const favoritesQuery = useFavorites(session);
  const removeFavoriteMutation = useRemoveFavoriteMutation();

  const failure = favoritesQuery.error ?? removeFavoriteMutation.error;
  const errorMessage = failure ? accountErrorMessage(accountActionResultFromError(failure)) : null;

  return {
    signedIn: session !== null,
    isLoading: sessionQuery.isPending || (session !== null && favoritesQuery.isPending),
    items: favoritesQuery.data ?? [],
    removingId: removeFavoriteMutation.isPending
      ? (removeFavoriteMutation.variables ?? null)
      : null,
    errorMessage,
    onRemove: (targetId: string) => {
      removeFavoriteMutation.mutate(targetId);
    },
    onShowOnMap: (targetId: string) => {
      const neighborhoodId = neighborhoodIdFromFavoriteTarget(targetId);
      void navigate({
        to: "/map",
        search: (previous) =>
          neighborhoodId === null ? previous : searchWithNeighborhood(previous, neighborhoodId),
      });
    },
    onSignIn: () => {
      void navigate({ to: "/login" });
    },
    onExploreMap: () => {
      void navigate({ to: "/map" });
    },
  };
}
