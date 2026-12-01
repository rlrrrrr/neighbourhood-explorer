import { fbs, fbt } from "fbtee";
import { FeatheredImage } from "../../components/ui/feathered-image";

const HOME_NEIGHBORHOOD_NAMES = [
  "Kadıköy",
  "Beşiktaş",
  "Üsküdar",
  "Balat",
  "Moda",
  "Cihangir",
] as const;

const HOME_PHOTOS = [
  {
    key: "ayasofya",
    file: "ayasofya-portrait.webp",
    credit: "Shifan Hassan · Unsplash",
    alt: () =>
      fbs(
        "Ayasofya encadrée par des fleurs roses, sous un ciel bleu",
        "Alt text of the Ayasofya photo on the home page",
      ),
    caption: () => fbt("Ayasofya", "Caption of the Ayasofya photo on the home page"),
  },
  {
    key: "dolmabahce",
    file: "dolmabahce-portrait.webp",
    credit: "Meric Dagli · Unsplash",
    alt: () =>
      fbs(
        "Le portail du palais de Dolmabahçe ouvre une vue sur le Bosphore",
        "Alt text of the Dolmabahçe photo on the home page",
      ),
    caption: () => fbt("Dolmabahçe", "Caption of the Dolmabahçe photo on the home page"),
  },
] as const;

export function NeighborhoodsSection() {
  return (
    <section className="relative isolate overflow-clip">
      <span
        aria-hidden="true"
        className="motif-ornament motif-sprig -end-4 top-12 -z-10 hidden h-[36rem] w-44 xl:block"
      />
      <div className="mx-auto grid w-full max-w-6xl gap-10 px-4 py-20 sm:px-8 lg:grid-cols-[2fr_3fr] lg:items-center lg:gap-16 lg:py-28">
        <div>
          <h2 className="m-0 text-sm font-semibold text-text-secondary">
            <fbt desc="Label above the neighbourhood names on the home page">Les quartiers</fbt>
          </h2>
          <ul className="mt-4 mb-0 flex list-none flex-wrap items-baseline gap-x-6 p-0 lg:flex-col lg:items-start">
            {HOME_NEIGHBORHOOD_NAMES.map((name) => (
              <li
                key={name}
                lang="tr"
                dir="ltr"
                className="text-[clamp(2.5rem,6vw,4.5rem)] leading-[1.15] font-bold tracking-[-0.035em]"
              >
                {name}
              </li>
            ))}
          </ul>
        </div>
        <ul className="m-0 grid list-none grid-cols-2 gap-3 p-0 sm:gap-6">
          {HOME_PHOTOS.map((photo) => (
            <li key={photo.key} className="even:mt-12 lg:even:mt-20">
              <figure className="m-0">
                <FeatheredImage
                  src={`/assets/${photo.file}`}
                  alt={photo.alt()}
                  loading="lazy"
                  decoding="async"
                  className="aspect-[3/4] w-full"
                />
                <figcaption className="px-3 pt-2 text-xs text-text-secondary">
                  <span className="font-semibold text-text">{photo.caption()}</span>
                  <span aria-hidden="true"> · </span>
                  {photo.credit}
                </figcaption>
              </figure>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}
