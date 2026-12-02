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
 * Fond du hero : la photo avec une profondeur estimée sur l'appareil, qui suit le pointeur
 * (ou l'inclinaison du téléphone) et se balance doucement au repos. Un seul calque : l'image se
 * déforme sans jamais se dédoubler. Sans WebGPU, ou si le modèle ne se charge pas, la photo
 * reste fixe. L'image est décorative et identique en clair et en sombre.
 */
export function HeroParallax() {
  const reducedMotion = usePrefersReducedMotion();

  useEffect(() => {
    void import("img-auto-parallax/define");
  }, []);

  return (
    <>
      <div aria-hidden="true" className="absolute inset-0 z-0">
        <img-auto-parallax
          src={ARCH_IMAGE}
          alt=""
          width="1376"
          height="768"
          focus-blur="0.4"
          focus-blur-on="hover"
          smoothing="300"
          idle="sway"
          // Le texte recouvre le centre de la photo : le pointeur est suivi sur toute la page.
          trigger-target="document"
          cache-depth-map="indexeddb"
          disabled={reducedMotion}
          className="absolute inset-0 block size-full object-cover object-[50%_62%]"
        />
      </div>
      <div
        aria-hidden="true"
        className="home-hero-fade pointer-events-none absolute inset-x-0 bottom-0 z-20 h-40"
      />
    </>
  );
}
