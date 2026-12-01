import { FeatheredImage } from "../../components/ui/feathered-image";

const MINIATURE_BANDS = {
  huntDetail: { file: "hunt-detail.webp", position: "50% 45%" },
  hunt: { file: "hunt.webp", position: "50% 6%" },
} as const;

/* Respiration entre deux sections : purement décorative. */
export function MiniatureBand({ name }: { name: keyof typeof MINIATURE_BANDS }) {
  const band = MINIATURE_BANDS[name];

  return (
    <div className="px-4 pt-4 sm:px-8">
      <FeatheredImage
        src={`/assets/miniatures/${band.file}`}
        alt=""
        loading="lazy"
        decoding="async"
        className="mx-auto h-[clamp(11rem,30vw,24rem)] w-full max-w-6xl"
        style={{ objectPosition: band.position }}
      />
    </div>
  );
}
