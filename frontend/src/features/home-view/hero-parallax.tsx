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
 * Le plan lointain (ville, détroit, ciel) est derrière le texte et bouge ; l'arche est devant
 * et reste fixe. Sans WebGPU, ou si le modèle ne se charge pas, la photo reste fixe.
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
    "cache-depth-map": "indexeddb" as const,
    className: "absolute inset-0 block size-full object-cover object-[50%_62%]",
  };

  return (
    <>
      {/* Seul le fond (ville, détroit, ciel) bouge. Le plan de netteté est calé sur l'arche,
          donc tout le décalage va au fond et reste faible. */}
      <div aria-hidden="true" className="absolute inset-0 z-0">
        <img-auto-parallax
          {...shared}
          layer="background"
          strength={0.014}
          smoothing={420}
          focus-depth={1}
          idle={reducedMotion ? "none" : "sway"}
          trigger="page-hover gyro"
          disabled={reducedMotion}
        />
      </div>
      {/* L'arche reste immobile : sans décalage, sa découpe ne peut pas se dédoubler. */}
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 z-20">
        <img-auto-parallax
          {...shared}
          layer="foreground"
          strength={0}
          idle="none"
          trigger="manual"
        />
      </div>
      <div
        aria-hidden="true"
        className="home-hero-fade pointer-events-none absolute inset-x-0 bottom-0 z-20 h-40"
      />
    </>
  );
}
