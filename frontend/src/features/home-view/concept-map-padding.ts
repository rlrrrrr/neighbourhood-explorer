const CONTENT_MAX_WIDTH = 1152;
const CONTENT_GUTTER = 32;
const PANEL_WIDTH = 336;
const PANEL_GAP = 24;
const WIDE_BREAKPOINT = 1024;

/* Sur grand écran, la ville se cadre à côté de la fiche posée sur la carte. */
export function conceptMapPadding({
  width,
  isRightToLeft,
}: {
  width: number;
  isRightToLeft: boolean;
}) {
  if (width < WIDE_BREAKPOINT) {
    return { top: 16, bottom: 16, left: 16, right: 16 };
  }

  const panelEdge =
    Math.max(0, (width - CONTENT_MAX_WIDTH) / 2) + CONTENT_GUTTER + PANEL_WIDTH + PANEL_GAP;

  const farEdge = 72;

  return {
    top: 32,
    bottom: 32,
    left: isRightToLeft ? farEdge : panelEdge,
    right: isRightToLeft ? panelEdge : farEdge,
  };
}
