export function neighborhoodIdFromFavoriteTarget(targetId: string): number | null {
  if (!/^[1-9][0-9]*$/.test(targetId)) {
    return null;
  }

  const neighborhoodId = Number(targetId);

  return Number.isSafeInteger(neighborhoodId) ? neighborhoodId : null;
}
