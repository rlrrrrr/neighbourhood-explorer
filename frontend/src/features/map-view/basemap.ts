const basemapStyleUrl = import.meta.env.VITE_BASEMAP_STYLE_URL;
const basemapDarkStyleUrl = import.meta.env.VITE_BASEMAP_DARK_STYLE_URL;

export const basemapStyles = basemapStyleUrl
  ? {
      light: basemapStyleUrl,
      dark: basemapDarkStyleUrl ?? basemapStyleUrl,
    }
  : undefined;
