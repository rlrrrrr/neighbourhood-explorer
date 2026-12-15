import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vite-plus/test";
import { HeroParallax } from "./hero-parallax";

describe("hero parallax", () => {
  it("renders a plain high-priority image until WebGPU parallax is enabled", () => {
    const markup = renderToStaticMarkup(<HeroParallax />);

    expect(markup).toContain('src="/assets/istanbul-arch.webp"');
    expect(markup).toMatch(/fetchpriority="high"/i);
    expect(markup).not.toContain("img-auto-parallax");
  });
});
