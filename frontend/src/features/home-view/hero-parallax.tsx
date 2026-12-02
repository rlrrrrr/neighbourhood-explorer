import { useEffect, useState } from "react";

const ARCH_IMAGE = "/assets/istanbul-arch.webp";

const REDUCED_MOTION = "(prefers-reduced-motion: reduce)";

function usePrefersReducedMotion() {
  const [reduced, setReduced] = useState(
    () => typeof matchMedia === "function" && matchMedia(REDUCED_MOTION).matches,
  );

  useEffect(() => {
    if (typeof matchMedia !== "function") {
      return;
    }

    const query = matchMedia(REDUCED_MOTION);
    const update = () => setReduced(query.matches);

    query.addEventListener("change", update);

    return () => query.removeEventListener("change", update);
  }, []);

  return reduced;
}

/**
 * Fond du hero : une même photo posée deux fois, avec une profondeur estimée sur l'appareil.
 * Le plan lointain (ville, détroit, ciel) est derrière le texte, l'arche est devant et bouge
 * davantage. Sans WebGPU, ou si le modèle ne se charge pas, la photo reste fixe.
 * L'image est décorative et identique en clair et en sombre.
 */
export function HeroParallax() {
  const reducedMotion = usePrefersReducedMotion();

  useEffect(() => {
    void import("img-auto-parallax/define");
  }, []);

  const shared = {
    src: ARCH_IMAGE,
    alt: "",
    cutoff: 0.55,
    // Décalage maximal entre les deux plans : assez petit pour que la zone de l'arche
    // reconstituée derrière elle ne se voie pas, assez grand pour sentir la profondeur.
    strength: 0.012,
    smoothing: 420,
    "focus-depth": 0.55,
    idle: reducedMotion ? ("none" as const) : ("sway" as const),
    trigger: "page-hover gyro",
    disabled: reducedMotion,
    "cache-depth-map": "indexeddb" as const,
    className: "absolute inset-0 block size-full object-cover object-[50%_62%]",
  };

  return (
    <>
      <div aria-hidden="true" className="absolute inset-0 z-0">
        <img-auto-parallax {...shared} layer="background" />
      </div>
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 z-20">
        <img-auto-parallax {...shared} layer="foreground" />
      </div>
      <div
        aria-hidden="true"
        className="home-hero-fade pointer-events-none absolute inset-x-0 bottom-0 z-20 h-40"
      />
    </>
  );
}
