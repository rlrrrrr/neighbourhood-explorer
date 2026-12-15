import { useEffect, useState } from "react";

const ARCH_IMAGE = "/assets/istanbul-arch.webp";
const ARCH_DEPTH_IMAGE = "/assets/istanbul-arch.depth.webp";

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

async function hasWebGpuAdapter(): Promise<boolean> {
  if (typeof navigator === "undefined" || !("gpu" in navigator)) {
    return false;
  }

  try {
    return (await navigator.gpu.requestAdapter()) !== null;
  } catch {
    return false;
  }
}

const ARCH_IMAGE_CLASSES = "absolute inset-0 block size-full object-cover object-[50%_62%]";

/**
 * Fond du hero : la photo avec une profondeur précompilée, qui suit le pointeur (ou l'inclinaison
 * du téléphone) et se balance doucement au repos. Le module de parallaxe n'est chargé que si
 * WebGPU est disponible et que la réduction de mouvement n'est pas demandée ; sinon la photo
 * reste une image fixe.
 */
export function HeroParallax() {
  const reducedMotion = usePrefersReducedMotion();
  const [parallaxReady, setParallaxReady] = useState(false);

  useEffect(() => {
    if (reducedMotion) {
      setParallaxReady(false);

      return;
    }

    let cancelled = false;

    async function enableParallax() {
      if (!(await hasWebGpuAdapter())) {
        return;
      }

      await import("img-auto-parallax/define");

      if (!cancelled) {
        setParallaxReady(true);
      }
    }

    void enableParallax();

    return () => {
      cancelled = true;
    };
  }, [reducedMotion]);

  return (
    <>
      <div aria-hidden="true" className="absolute inset-0 z-0">
        {parallaxReady ? (
          <img-auto-parallax
            src={ARCH_IMAGE}
            src-depth={ARCH_DEPTH_IMAGE}
            alt=""
            width="1376"
            height="768"
            fetchpriority="high"
            focus-blur="0.4"
            focus-blur-on="hover"
            smoothing="300"
            idle="sway"
            // Le texte recouvre le centre de la photo : le pointeur est suivi sur toute la page.
            trigger-target="document"
            className={ARCH_IMAGE_CLASSES}
          />
        ) : (
          <img
            src={ARCH_IMAGE}
            alt=""
            width="1376"
            height="768"
            fetchPriority="high"
            className={ARCH_IMAGE_CLASSES}
          />
        )}
      </div>
      <div
        aria-hidden="true"
        className="home-hero-fade pointer-events-none absolute inset-x-0 bottom-0 z-20 h-40"
      />
    </>
  );
}
