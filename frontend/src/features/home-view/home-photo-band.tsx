import { fbs, fbt } from "fbtee";
import { FeatheredImage } from "../../components/ui/feathered-image";

const HOME_PHOTOS = [
  {
    key: "ayasofya",
    file: "shifan-hassan-C84cP0Q2j3E-unsplash.webp",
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
    file: "meric-dagli-kq6undvTxWE-unsplash.webp",
    credit: "Meric Dagli · Unsplash",
    alt: () =>
      fbs(
        "Le portail du palais de Dolmabahçe ouvre une vue sur le Bosphore",
        "Alt text of the Dolmabahçe photo on the home page",
      ),
    caption: () => fbt("Dolmabahçe", "Caption of the Dolmabahçe photo on the home page"),
  },
  {
    key: "bogaz",
    file: "mehmet-bozgedik-4JilsL1_rrA-unsplash.webp",
    credit: "Mehmet Bozgedik · Unsplash",
    alt: () =>
      fbs(
        "Panorama du Bosphore et de son pont, depuis les hauteurs",
        "Alt text of the Bosphore photo on the home page",
      ),
    caption: () => fbt("Au-dessus du Bosphore", "Caption of the Bosphore photo on the home page"),
  },
] as const;

export function HomePhotoBand() {
  return (
    <section className="relative isolate overflow-clip">
      <div className="mx-auto w-full max-w-6xl px-4 py-8 sm:px-8 sm:py-12">
        <ul className="m-0 grid list-none grid-cols-1 gap-4 p-0 sm:grid-cols-3 sm:gap-6">
          {HOME_PHOTOS.map((photo, index) => (
            <li key={photo.key}>
              <figure className="m-0">
                <FeatheredImage
                  src={`/assets/${photo.file}`}
                  alt={photo.alt()}
                  loading={index === 0 ? "eager" : "lazy"}
                  fetchPriority={index === 0 ? "high" : "auto"}
                  decoding="async"
                  className="h-44 w-full sm:h-52"
                />
                <figcaption className="pt-2 text-xs text-text-secondary">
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
