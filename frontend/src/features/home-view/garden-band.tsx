import { FeatheredImage } from "../../components/ui/feathered-image";

const GARDEN_BANDS = {
  damask: { file: "damask.webp", position: "50% 50%" },
  tulips: { file: "tulips.webp", position: "50% 55%" },
  rosettes: { file: "rosettes.webp", position: "50% 50%" },
} as const;

/* Respiration entre deux sections : un jardin de carreaux dans lequel on avance en défilant.
   Purement décoratif. */
export function GardenBand({ name }: { name: keyof typeof GARDEN_BANDS }) {
  const band = GARDEN_BANDS[name];

  return (
    <div className="px-4 py-4 sm:px-8">
      <FeatheredImage
        src={`/assets/garden/${band.file}`}
        alt=""
        loading="lazy"
        decoding="async"
        className="garden-band mx-auto h-[clamp(11rem,30vw,24rem)] w-full max-w-6xl"
        style={{ objectPosition: band.position }}
      />
    </div>
  );
}
