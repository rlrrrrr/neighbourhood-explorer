import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vite-plus/test";
import "../../app/locale-runtime";
import { HomePhotoBand } from "./home-photo-band";

describe("home photo band", () => {
  it("keeps every below-the-fold photo lazy and out of the LCP priority", () => {
    const markup = renderToStaticMarkup(<HomePhotoBand />);

    expect(markup.match(/loading="lazy"/g)).toHaveLength(3);
    expect(markup).not.toContain('loading="eager"');
    expect(markup).not.toMatch(/fetchpriority="high"/i);
  });
});
