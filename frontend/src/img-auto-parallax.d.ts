import type { DetailedHTMLProps, HTMLAttributes } from "react";

// L'élément personnalisé <img-auto-parallax> accepte ses options comme attributs.
declare module "react" {
  namespace JSX {
    interface IntrinsicElements {
      "img-auto-parallax": DetailedHTMLProps<HTMLAttributes<HTMLElement>, HTMLElement> & {
        src?: string;
        alt?: string;
        layer?: "image" | "foreground" | "flat" | "background";
        cutoff?: number;
        strength?: number;
        smoothing?: number;
        "focus-depth"?: number;
        idle?: "none" | "sway";
        trigger?: string;
        disabled?: boolean;
        "cache-depth-map"?: "session" | "indexeddb" | "none";
      };
    }
  }
}
