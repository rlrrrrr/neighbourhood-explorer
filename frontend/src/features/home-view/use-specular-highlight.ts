import { useEffect } from "react";

/**
 * Pose sur chaque motif d'ornement la position du pointeur dans son propre repère
 * (--spec-x, --spec-y), pour que le reflet spéculaire de son trait suive la souris.
 * Hors pointeur, ou si le système demande de réduire les mouvements, le reflet reste
 * à son balayage lent.
 */
export function useSpecularHighlight() {
  useEffect(() => {
    if (
      typeof matchMedia === "function" &&
      matchMedia("(prefers-reduced-motion: reduce)").matches
    ) {
      return;
    }

    let frame = 0;
    let pointer: { x: number; y: number } | null = null;

    const apply = () => {
      frame = 0;

      for (const motif of document.querySelectorAll<HTMLElement>(".motif-ornament")) {
        if (pointer === null) {
          motif.style.removeProperty("--spec-x");
          motif.style.removeProperty("--spec-y");
          continue;
        }

        const box = motif.getBoundingClientRect();

        motif.style.setProperty("--spec-x", `${pointer.x - box.left}px`);
        motif.style.setProperty("--spec-y", `${pointer.y - box.top}px`);
      }
    };

    const schedule = () => {
      if (frame === 0) {
        frame = requestAnimationFrame(apply);
      }
    };

    const onMove = (event: PointerEvent) => {
      pointer = { x: event.clientX, y: event.clientY };
      schedule();
    };

    const onLeave = () => {
      pointer = null;
      schedule();
    };

    document.addEventListener("pointermove", onMove, { passive: true });
    document.documentElement.addEventListener("pointerleave", onLeave);

    return () => {
      document.removeEventListener("pointermove", onMove);
      document.documentElement.removeEventListener("pointerleave", onLeave);

      if (frame !== 0) {
        cancelAnimationFrame(frame);
      }
    };
  }, []);
}
