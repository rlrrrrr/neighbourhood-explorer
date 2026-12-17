import type { DetailedHTMLProps, HTMLAttributes } from "react";

// L'élément personnalisé <img-auto-parallax> accepte ses options comme attributs.
declare module "react" {
  namespace JSX {
    interface IntrinsicElements {
      "img-auto-parallax": DetailedHTMLProps<HTMLAttributes<HTMLElement>, HTMLElement> & {
        src?: string;
        "src-depth"?: string;
        alt?: string;
        fetchpriority?: "high" | "low" | "auto";
        width?: number | string;
        height?: number | string;
        strength?: number | string;
        smoothing?: number | string;
        idle?: "none" | "sway";
        trigger?: string;
        "trigger-target"?: "self" | "document" | (string & {});
        "focus-depth"?: number | string;
        "focus-blur"?: number | string;
        "focus-blur-on"?: "always" | "hover";
        disabled?: boolean;
      };
    }
  }
}
