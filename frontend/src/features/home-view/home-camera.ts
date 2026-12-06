/* Cadrage de la page d'accueil : le regard remonte le Bosphore depuis son entrée sud. */
type HomeCamera = {
  center: [number, number];
  zoom: number;
  pitch: number;
  bearing: number;
};

export const HOME_CAMERA: HomeCamera = {
  center: [29.02, 41.045],
  zoom: 11.2,
  pitch: 62,
  bearing: 20,
};

export const HOME_CAMERA_ENTRANCE_MS = 2600;
