import { Map } from "../../components/ui/map";
import { isDarkTheme } from "../../app/theme";
import { basemapStyles } from "../map-view/basemap";
import { useDocumentTheme } from "../map-view/use-document-theme";
import { HomeBackdropLayers } from "./home-backdrop-layers";
import { HOME_CAMERA } from "./home-camera";

export function HomeBackdropMap() {
  const themeName = useDocumentTheme();

  return (
    <Map
      {...HOME_CAMERA}
      pitch={28}
      maxPitch={70}
      interactive={false}
      theme={isDarkTheme(themeName) ? "dark" : "light"}
      styles={basemapStyles}
      blank={basemapStyles === undefined}
      className="h-full w-full"
    >
      <HomeBackdropLayers themeName={themeName} hasBasemap={basemapStyles !== undefined} />
    </Map>
  );
}
