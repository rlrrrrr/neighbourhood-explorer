import { fbt } from "fbtee";
import { ArrowUpRight } from "lucide-react";
import { Button } from "../../components/ui/button";
import { entryDescription } from "./entry-copy";
import { SectionHeading } from "./section-heading";

/* Les sources déclarées dans data/sources, et le fond de carte. */
const HOME_SOURCES = [
  {
    name: "OpenStreetMap",
    url: "https://www.openstreetmap.org/copyright",
    role: () => fbt("Rues, lieux et limites", "What OpenStreetMap provides"),
  },
  {
    name: "OpenFreeMap",
    url: "https://openfreemap.org/",
    role: () => fbt("Fond de carte", "What OpenFreeMap provides"),
  },
  {
    name: "WorldPop",
    url: "https://www.worldpop.org/",
    role: () => fbt("Répartition de la population", "What WorldPop provides"),
  },
  {
    name: "TÜİK",
    url: "https://www.tuik.gov.tr/",
    role: () =>
      fbt("Population officielle par district", "What the Turkish statistics office provides"),
  },
  {
    name: "ESA WorldCover",
    url: "https://esa-worldcover.org/",
    role: () => fbt("Occupation du sol", "What ESA WorldCover provides"),
  },
  {
    name: "İBB Open Data",
    url: "https://data.ibb.gov.tr/",
    role: () => fbt("Transports et bâtiments", "What the Istanbul open data portal provides"),
  },
] as const;

export function SourcesSection({ onOpenData }: { onOpenData: () => void }) {
  return (
    <section className="relative isolate overflow-clip">
      <span
        aria-hidden="true"
        className="motif-ornament motif-leaf-curved -end-10 -top-2 -z-10 h-24 w-44 lg:-end-12 lg:top-10 lg:h-52 lg:w-96"
      />
      <div className="mx-auto w-full max-w-6xl px-4 py-20 sm:px-8 lg:py-28">
        <SectionHeading
          label={<fbt desc="Label above the data section of the home page">Les données</fbt>}
          title={<fbt desc="Title of the data section of the home page">D'où ça vient.</fbt>}
        />
        <p className="mt-4 mb-0 text-lg text-text-secondary">{entryDescription("data")}</p>
        <ul className="mt-10 mb-0 list-none border-t-2 border-text p-0">
          {HOME_SOURCES.map((source) => (
            <li key={source.name} className="border-b border-border">
              <a
                href={source.url}
                target="_blank"
                rel="noreferrer"
                className="group flex items-center justify-between gap-6 py-5 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-action"
              >
                <span
                  dir="ltr"
                  className="text-xl font-bold tracking-tight underline-offset-4 group-hover:underline sm:text-2xl"
                >
                  {source.name}
                </span>
                <span className="flex items-center gap-3 text-end text-sm text-text-secondary sm:text-base">
                  {source.role()}
                  <ArrowUpRight
                    aria-hidden="true"
                    className="size-4 shrink-0 transition-transform duration-200 group-hover:-translate-y-0.5 group-hover:translate-x-0.5 rtl:-scale-x-100"
                  />
                </span>
              </a>
            </li>
          ))}
        </ul>
        <Button variant="outline" size="lg" className="mt-10" onClick={onOpenData}>
          <fbt desc="Button opening the data view from the home page">Voir les données</fbt>
        </Button>
      </div>
    </section>
  );
}
