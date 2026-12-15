import type { ReactNode } from "react";
import { fbs } from "fbtee";
import type { EntryView } from "./entry-copy";
import { entryTitle } from "./entry-copy";

const FOOTER_VIEWS = ["chat", "map", "data"] as const satisfies readonly EntryView[];

const REPOSITORY_URL = "https://github.com/rlrrrrr/neighbourhood-explorer";
const IMAGE_CREDITS_URL = `${REPOSITORY_URL}/blob/main/CREDITS.md`;

const LINK_CLASSES =
  "inline-flex min-h-9 cursor-pointer items-center text-sm underline-offset-4 opacity-85 hover:underline hover:opacity-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-current";

/* L'image occupe le bas ; le texte se pose dans le ciel fondu. */
export function HomeFooter({ onNavigate }: { onNavigate: (view: EntryView) => void }) {
  return (
    <footer>
      <div className="relative isolate flex flex-col pb-64 sm:pb-80 lg:min-h-[clamp(40rem,56vw,64rem)] lg:pb-0">
        {/* Sur écran étroit l'image reste sous les colonnes, pour que le texte garde un fond uni. */}
        <div className="absolute inset-x-0 bottom-0 -z-10 h-96 sm:h-[30rem] lg:h-full">
          <img
            src="/assets/footer-istanbul.webp"
            alt={fbs(
              "Image d'Istanbul au crépuscule : la tour de Galata, la Corne d'Or et une mosquée sous un croissant de lune",
              "Alt text of the generated image in the home page footer",
            )}
            loading="lazy"
            decoding="async"
            className="home-footer-art absolute inset-0 size-full object-cover object-[12%_100%] sm:object-bottom"
          />
        </div>
        <div className="mx-auto flex w-full max-w-6xl flex-col gap-10 px-4 pt-16 sm:px-8 lg:flex-row lg:justify-between lg:pt-20">
          <div className="max-w-xs">
            <p dir="ltr" className="m-0 text-3xl font-bold tracking-tight rtl:text-right">
              Neighbourhood Explorer
            </p>
            <p className="mt-3 mb-0 text-base leading-relaxed">
              <fbt desc="Tagline in the home page footer">
                Istanbul, quartier par quartier, avec des données ouvertes.
              </fbt>
            </p>
            <p className="mt-4 mb-0 text-xs opacity-80">
              <fbt desc="Statement about the project in the home page footer">
                Projet étudiant, non commercial · 2026
              </fbt>
            </p>
          </div>
          <div className="grid grid-cols-2 gap-x-10 gap-y-8 sm:grid-cols-3 sm:gap-x-16">
            <FooterColumn
              title={<fbt desc="Footer column listing the views of the app">Explorer</fbt>}
            >
              {FOOTER_VIEWS.map((view) => (
                <li key={view}>
                  <button type="button" className={LINK_CLASSES} onClick={() => onNavigate(view)}>
                    {entryTitle(view)}
                  </button>
                </li>
              ))}
            </FooterColumn>
            <FooterColumn title={<fbt desc="Footer column about the project">Projet</fbt>}>
              <FooterLink href={REPOSITORY_URL}>
                <fbt desc="Footer link to the source code">Code source</fbt>
              </FooterLink>
              <FooterLink href={`${REPOSITORY_URL}/issues`}>
                <fbt desc="Footer link to report an issue">Signaler un problème</fbt>
              </FooterLink>
            </FooterColumn>
            <FooterColumn title={<fbt desc="Footer column listing credits">Crédits</fbt>}>
              <FooterLink href="https://www.openstreetmap.org/copyright">
                <bdi dir="ltr">© OpenStreetMap</bdi>
              </FooterLink>
              <FooterLink href="https://openfreemap.org/">OpenFreeMap</FooterLink>
              <FooterLink href={IMAGE_CREDITS_URL}>
                <fbt desc="Footer link to the image credits">Crédits images</fbt>
              </FooterLink>
              <li className="inline-flex min-h-9 items-center text-sm opacity-85">
                <fbt desc="Credit of the generated image in the home page footer">
                  Image générée avec Gemini
                </fbt>
              </li>
            </FooterColumn>
          </div>
        </div>
      </div>
      <div className="mx-auto w-full max-w-6xl px-4 py-6 text-xs text-text-secondary sm:px-8">
        <p className="m-0">
          <fbt desc="Data attributions in the home page footer">
            Données : © les contributeurs d'OpenStreetMap (ODbL), WorldPop (CC BY 4.0), ESA
            WorldCover 2021 (CC BY 4.0), TÜİK, İBB Open Data. Fond de carte : OpenFreeMap.
          </fbt>
        </p>
        <p className="mt-2 mb-0">
          <fbt desc="Image credits in the home page footer">
            Photos : Unsplash · Image de pied de page : générée avec Gemini.
          </fbt>
        </p>
      </div>
    </footer>
  );
}

function FooterColumn({ title, children }: { title: ReactNode; children: ReactNode }) {
  return (
    <div>
      <h2 className="m-0 text-sm font-bold">{title}</h2>
      <ul className="mt-2 mb-0 list-none p-0">{children}</ul>
    </div>
  );
}

function FooterLink({ href, children }: { href: string; children: ReactNode }) {
  return (
    <li>
      <a href={href} target="_blank" rel="noreferrer" className={LINK_CLASSES}>
        {children}
      </a>
    </li>
  );
}
