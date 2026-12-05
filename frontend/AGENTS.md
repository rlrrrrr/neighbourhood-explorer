# AGENTS.md : frontend

Complète `../AGENTS.md` (règles communes, tests, style, autonomie). Ici : tout ce qui est propre au frontend. Direction produit et design validée : `../docs/product-direction.md`.

## Responsabilités

Le frontend **affiche et manipule l'état de la vue**. Il ne calcule ni score, ni classement, ni explication, ni agrégat de district : tout cela vient du backend (`../backend/AGENTS.md`). Il ne dépend pas de l'IA pour afficher la carte.

Trois vues de même niveau, reliées par une barre de navigation toujours visible (en bas sur mobile, en haut sur bureau) et par un bouton **« Voir sur la carte »** :

| Vue         | Rôle                                                                                                                          |
| ----------- | ----------------------------------------------------------------------------------------------------------------------------- |
| **Chat**    | Écrire ce qu'on cherche ; résultat de correspondance (5 à 10 cartes avec pourcentage et raisons) ; aucune édition de critères |
| **Carte**   | Quartiers colorés (lentille : catégories + métrique affichée), fiche de quartier, isochrones                                  |
| **Données** | Liste de classement par métrique brute : regroupée par district, triable, valeurs brutes avec unité et date                   |

Navigation mobile : la barre reste **en haut**, sur deux lignes sous `sm` (marque et sélecteurs, puis les trois vues), ce qui supprime le débordement horizontal. La variante **barre en bas est abandonnée** (décision du 17/10/2026) ; `../docs/ux-ui-review.md` reste le tableau de suivi (document de travail local : `docs/` est ignoré par Git).

Chaque vue est adressable : `/` (accueil), `/chat`, `/map`, `/data`, avec le quartier sélectionné (`neighborhood`) et la métrique de classement (`sort`, `order`) dans l'URL. Un lien partagé ou un rafraîchissement recharge la même vue.

## Pile

| Domaine              | Choix                                                                                                                          |
| -------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| Outillage            | Vite+ (`vp`) pour tout : dev, vérifications, tests, build                                                                      |
| Routage              | TanStack Router (routes de code dans `app/router.tsx` et `app/routes.tsx` ; validation d'URL dans `app/url-state.ts`)          |
| UI                   | React + TypeScript en mode strict ; **React Compiler** activé (`react({ compiler: true })` via `oxc-transform-react`, Rust)    |
| Lint                 | Oxlint via Vite+ ; règles **anti-slop** épinglées et vendored dans `tools/oxlint/anti-slop/` (aucun paquet npm officiel)       |
| Internationalisation | fbtee 5 : traductions inline (`<fbt>`, `fbt()`, `fbs()`), compilées par le plugin Vite ; locales fr (source), en, tr, ar       |
| Données serveur      | TanStack Query                                                                                                                 |
| Tableau              | TanStack Table v9 (`@tanstack/react-table`) + primitives `components/ui/table.tsx` (recette data-table shadcn, adaptée)        |
| Carte                | mapcn (composants React au-dessus de MapLibre GL), fond OpenFreeMap                                                            |
| Graphiques           | TanStack Charts (**pré-alpha, version épinglée, usage isolé** dans `features/charts`)                                          |
| Styles               | Tailwind + shadcn/ui ; variantes avec tailwind-variants                                                                        |
| Contrat              | types générés avec openapi-typescript depuis `../backend/openapi/openapi.v1.json` ; validation à la frontière avec zod         |
| Tests                | Vitest (tests de rendu en SSR via `renderToStaticMarkup`) ; Testing Library et fast-check **non installés**, décision reportée |

Routage : décidé le 17/10/2026 — **TanStack Router**, routes de code (pas de plugin ni de fichier généré), chemins en anglais (`/`, `/chat`, `/map`, `/data`). L'état partagé vit dans l'URL ; `app/url-state.ts` porte le contrat : validation d'entrée, chemins, et l'analyse stricte de la requête (`parseSearchString` / `stringifySearchObject` — toute valeur reste une chaîne, encodage de formulaire UTF-8, paramètres écrits dans un ordre stable) branchée sur le routeur. Paramètres actuels : `neighborhood`, `criteria`, `sort`, `order`.

## Structure : un dossier par fonctionnalité

Noms de fichiers explicites en **kebab-case**, **aucun barrel file** (pas de `index.ts` qui ré-exporte) : on importe depuis le fichier qui définit.

```
src/
├── app/                      # coque : routage (router, routes, url-state), barre de navigation, fournisseurs, thème, locales (locale-runtime, locale-context, language-switcher)
├── features/
│   ├── criteria/             # état des critères partagé, encodage dans l'URL
│   ├── metrics/              # schéma de réponse et présentation des métriques (carte + données)
│   ├── chat-view/            # vue Chat
│   ├── map-view/             # vue Carte (couches, commandes de carte, fiches)
│   ├── data-view/            # vue Données (tableau de classement)
│   ├── neighborhood-detail/
│   ├── compare/
│   ├── selection/            # quartiers enregistrés (localStorage)
│   ├── isochrones/
│   ├── charts/               # seule porte d'entrée vers TanStack Charts
│   └── explore-feed/         # phase ultérieure
├── generated/                # types OpenAPI (jamais édités à la main)
├── translations/             # catalogues fbtee compilés (générés par `mise i18n`, commités, jamais édités à la main)
└── design-tokens/            # jetons de couleur par rôle
```

Pas de `utils`, `helpers`, `common`, `misc`. Du code partagé n'existe que quand plusieurs fonctionnalités l'utilisent réellement, et il se place dans la fonctionnalité la plus proche.

## Contrat backend (résumé)

Source de vérité : `../backend/openapi/openapi.v1.json`. Ne jamais deviner un champ : regénérer les types. Besoin d'un changement de contrat : le noter dans `../docs/contract-requests.md`.

| Endpoint                                                              | Usage côté frontend                                                                                                                                                                                                                                                            |
| --------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `GET /api/v1/cities`                                                  | liste des villes                                                                                                                                                                                                                                                               |
| `GET /api/v1/cities/{cityId}/neighborhoods`                           | géométries simplifiées, cacheables                                                                                                                                                                                                                                             |
| `GET /api/v1/metrics`                                                 | définitions, source, date                                                                                                                                                                                                                                                      |
| `GET /api/v1/cities/{cityId}/metric-values?metrics=`                  | valeurs compactes pour la carte et le tableau                                                                                                                                                                                                                                  |
| `GET /api/v1/neighborhoods/{id}` et `/metrics`                        | fiche détail                                                                                                                                                                                                                                                                   |
| `POST /api/v1/compare`                                                | 2 à 4 quartiers                                                                                                                                                                                                                                                                |
| `POST /api/v1/match`                                                  | interne au backend : le client n'envoie jamais de critères, le résultat arrive par `chat/turn`                                                                                                                                                                                 |
| `POST /api/v1/preferences/parse`                                      | interne (étape de `chat/turn`) : non appelé par le client                                                                                                                                                                                                                      |
| `POST /api/v1/chat/turn`                                              | `{ text, locale, mapContext: { cityId }, sessionId, clientRequestId, suggestionKey? }` → `202 { jobId, status, queuePosition }` ; le résultat (`matches`, `reference`, `coverage`, `actions[]`, `message` par gabarit, `../docs/judgments.md`) arrive par le suivi de la tâche |
| `GET /api/v1/ai/jobs/{jobId}`                                         | suivi de la tâche : `status` (`queued`, `running`, `done`, `failed`, `cancelled`), `stage` (`gates`, `understanding`, `wish`, `matching`), `queuePosition`, `result` ; polling toutes les 2 s, pas de flux SSE (`../docs/clef.md`)                                             |
| `DELETE /api/v1/ai/jobs/{jobId}`                                      | annule la tâche (bouton « Annuler »)                                                                                                                                                                                                                                           |
| `GET /api/v1/neighborhoods/{id}/isochrone`, `POST /api/v1/isochrones` | isochrones (quota)                                                                                                                                                                                                                                                             |
| `GET /api/v1/health`                                                  | santé, dont `ai: disabled \| warming \| ready \| unavailable`                                                                                                                                                                                                                  |

Erreurs immédiates (`application/problem+json`, `code` stable) : `ai_disabled`, `ai_unavailable`, `ai_busy` (503), `isochrone_quota_exceeded` (503), `invalid_text` (422), `job_already_running` (409), `job_not_found` (404). Échecs d'une tâche d'IA : `GET /ai/jobs/{jobId}` répond `200` avec `status: "failed"` et `error.code` parmi `ai_timeout`, `ai_unavailable`, `not_a_neighborhood_request`, `internal`.

## Correspondance : un résultat, jamais de critères à éditer

- Décision du 22 novembre 2026 : les **critères sont internes au matching** (`../docs/judgments.md`). Le frontend ne construit, n'édite ni n'encode aucun critère ; la lentille de la carte ne contient que des **catégories** et une **métrique affichée**.
- La méthode de parsing et d'interprétation est versionnée `preferences-v4` ; le frontend affiche `methodVersion` tel quel, sans le réécrire.
- Un seul état partagé : le **résultat de correspondance** du dernier tour du chat (`matches` avec `matchPercent`, `reasons`, `limits`, `reference`, `coverage`). Le chat, la carte (couche « Correspondance ») et la vue Données (colonne « Correspondance ») le lisent ; aucune vue n'en garde de copie locale.
- Le serveur renvoie des **codes** (`metricKey`, `effect`, `topic`) ; le frontend fabrique les phrases (fbtee) et n'affiche **jamais** de probabilité brute. `matchPercent` est un indice relatif à la ville, pas une probabilité.
- `coverage` est affichée honnêtement : `approximated` (« calme » est une approximation), `notCovered` (« Le prix n'est pas encore pris en compte »). Le texte de la personne ne va jamais dans l'URL (décision du 17/10/2026).
- **URL : à décider.** `?criteria=` disparaît avec cette décision. Reste à choisir si un lien rouvre le même résultat (identifiant de résultat stocké côté serveur, sans le texte, durée limitée) ou seulement la même vue (centre, zoom, métrique).
- **Transition :** `features/criteria` (boutons de critère, `criteria-url.ts`, rappel dans la lentille et dans la vue Données) correspond à l'ancien modèle. À retirer quand `chat/turn` renvoie le résultat ; d'ici là, ne rien y ajouter.
- **`sessionId` :** UUID généré au premier envoi, gardé dans `sessionStorage` (avec `try/catch`), renvoyé à chaque tour. Il ne sert qu'à rattacher `previous` côté backend ; ce n'est pas un secret.
- **Attente (80 à 115 s sans GPU) :** le suivi de la tâche vit **au-dessus des vues**, jamais dans le composant du chat. Polling toutes les 2 s tant que `status` vaut `queued` ou `running`. Indication d'avancement par étapes (`stage` : `gates`, `understanding`, `wish`, `matching`) avec des gabarits fixes fr, en, tr ; la carte reste utilisable ; bouton « Annuler ». `jobId` gardé dans l'état global et dans `sessionStorage` (avec `try/catch`) ; si la personne est sur une autre vue à la fin, une pastille apparaît sur « Chat » et le résultat s'affiche au retour. Un second envoi pendant une tâche active (`409 job_already_running`) reprend le suivi de la tâche existante, y compris le `jobId` renvoyé dans le ProblemDetails.
- Changements immédiats, **sans bouton « Appliquer »** ; pas de requête à chaque `mousemove`.

## Vue Chat

- Un champ de saisie ; le texte brut part tel quel (jamais reformulé côté client). Langues du texte libre : français et anglais ; turc en bêta (avertissement `locale_experimental`).
- Sous le champ, des **suggestions cliquables** (étiquette « Essaie par exemple » : Calme, Cafés, Métro proche). Un clic **envoie un message** dans le chat avec sa `suggestionKey` (`calm`, `cafes`, `metro`), comme si la personne l'avait écrit ; ce ne sont pas des critères que la personne règle. La liste est fixe, fournie par le code et localisée. Côté backend, une suggestion connue applique des critères prédéfinis **sans appeler le modèle** : elle produit un résultat même quand `AI_ENABLED=false` ou que CLEF est `unavailable`.
- Résultat d'un tour : 5 à 10 cartes de quartier avec `matchPercent` et les raisons principales, et un message gabarit « J'ai compris : … » en **lecture seule**.
- Critère incertain (`coverage.uncertain`) : une **question gabarit** sous les résultats (« Plus ou moins de {sujet} ? », boutons Plus, Moins, Peu importe). Le clic compose un **nouveau message** à partir du texte original et d'un suffixe gabarit (« plus de {sujet} », « moins de {sujet} », « aucune préférence sur {sujet} »), puis l'envoie par le flux normal de `chat/turn` ; le frontend n'écrit aucune autre phrase (décidé le 26 novembre 2026).
- Réponse : `message` (déjà composé par gabarit côté backend, affiché tel quel) et `actions[]`. Le frontend **n'écrit jamais de phrase d'explication lui-même**.
- Les `actions[]` sont validées avec zod puis exécutées : `ask`, `showMatches`, `openCard`, `fitBounds`. Une action inconnue est ignorée et journalisée en développement, jamais exécutée au hasard.
- `ask` : question de clarification avec choix rapides (par exemple choisir un quartier précis d'un district, ou résoudre `reference_ambiguous`).
- IA indisponible (`ai_disabled`, `ai_unavailable`, `ai_busy`, `ai_timeout`) : le chat **reste affiché** avec son état (« l'assistant est indisponible ») et ses suggestions cliquables, qui n'ont pas besoin du modèle et produisent quand même un résultat ; la carte, la vue Données et la recherche par nom de quartier continuent de marcher. Message hors sujet (`not_a_neighborhood_request`) : un message neutre invitant à décrire le quartier recherché.
- Référence de niveau district : afficher la puce « moyenne du district X » (`reference.profile = "district_weighted_mean"`) avec l'option de choisir un mahalle précis.

## Vue Carte

- mapcn au-dessus de MapLibre GL. Les besoins que mapcn ne couvre pas (couches de polygones, `feature-state`, regroupement de points, inclinaison) passent par l'instance MapLibre : **vérifier dans la documentation de la version installée** qu'on y a accès avant de coder.
- **mapcn vient du registre** `https://mapcn.dev/r/map.json` (MIT), pas du paquet npm `mapcn` (homonyme non officiel). Le composant est copié dans `components/ui/map.tsx` et adapté (imports `./cn`, jetons du projet, worker local) ; pour le mettre à jour, recopier le registre puis réappliquer ces adaptations, ne pas remplacer par le paquet npm.
- **Worker MapLibre auto-hébergé** : `node_modules/maplibre-gl/dist/maplibre-gl-worker.mjs` est copié dans `public/` et chargé depuis `${import.meta.env.BASE_URL}maplibre-gl-worker.mjs` ; jamais depuis un CDN. Recopier le worker après toute mise à jour de `maplibre-gl`.
- **Fond de carte** : OpenFreeMap, style _Positron_ par défaut (fond calme sous les quartiers colorés), _Dark_ pour le thème sombre ; URL dans `VITE_BASEMAP_STYLE_URL` et `VITE_BASEMAP_DARK_STYLE_URL` (jamais en dur). L'attribution (OpenFreeMap, OpenMapTiles, OpenStreetMap) est regroupée dans le contrôle d'attribution MapLibre, sans doublon fixe dans l'interface.
- **Configuration locale** : Vite charge le `.env` de la racine (`envDir: ".."`). `VITE_API_URL` vide = URLs relatives, servies en développement par le proxy Vite `/api` → `http://127.0.0.1:5080` ; le renseigner pour viser une API distante. Le build statique suppose le même proxy inverse en production.
- **État A2** : une seule couche, celle de la métrique de classement (`sort` de l'URL, repli `population_density`), lue depuis `GET /metrics`, `GET /cities/{cityId}/metric-values` et `GET /cities/{cityId}/neighborhoods`. TanStack Query porte le chargement (`use-map-data.ts`, union `loading | error | ready` + `reload`). Deux requêtes seulement, chacune propre à la ville et en `staleTime: Infinity` : `map-static` (définitions + géométries) et `map-values` (valeurs de **toutes** les métriques publiées, en un appel, via `features/metrics/city-metric-values.ts`, partagé avec la vue Données). Changer de métrique ne fait donc **aucune requête** : `createMapData` reconstruit la collection demandée depuis les valeurs déjà en mémoire, et la puce, la légende, la source et les polygones changent dans le même rendu (le fondu de 220 ms vient ensuite). C'est le budget « changement de métrique < 100 ms sans requête réseau ». Les géométries sont déjà simplifiées côté ETL (`display_geometry`), l'API ne simplifie pas à la volée.
- **Couleurs de la carte** : les jetons `--ramp-1..5`, `--no-data`, `--text`, `--border` sont lus sur `document.documentElement` et convertis en couleurs MapLibre (`color(srgb …)` → `rgba(...)`). Aucune couleur hexadécimale dans les composants de carte. La rampe reste à une teinte, valeur manquante en gris avec motif.
- **Hiérarchie et discrétion de la couche** : les polygones sont insérés avant la première couche `transportation` du fond (`beforeId` de `findChoroplethAnchorLayerId`), donc au-dessus des bâtiments mais sous les routes et les étiquettes. Le remplissage s'efface avec le zoom (0,85 en vue d'ensemble, 0,6 au zoom des mahalles, 0,35 au zoom fin, 0,18 à l'échelle de la rue) et la bordure s'épaissit (0,6 → 1,2 → 2,4 → 3 px) : l'aplat recule, la bordure garde l'unité identifiable, puis le fond de carte et l'infobulle prennent le relais. Les autoroutes et grands axes du fond sont estompés sous le zoom 12 par `basemap-road-toning.ts` (`line-opacity` interpolée), pour qu'ils ne découpent plus la ville en grandes zones. Ces valeurs sont épinglées par `choropleth-style.test.ts` et s'appliquent aussi après un changement de thème (le style est rechargé puis le toning réappliqué).
- **Survol** : une infobulle MapLibre (`.neighborhood-hover-popup`) donne le nom du mahalle et son ilçe et suit le curseur ; elle ne porte aucune information exclusive, le clic reste le chemin vers la fiche. Rien ne dépend du survol sur mobile.
- **Légende** : cinq crans avec **les valeurs brutes** aux positions normalisées de la rampe (0, 0,25, 0,5, 0,75 et 1) : pour chaque position, `choropleth-legend.ts` retient la valeur brute observée la plus proche de cette position normalisée, avec l'unité localisée, plus le motif « pas de donnée ». La légende décrit donc le même encodage que la couleur, y compris sur une métrique à zéros massifs (`percentile-v2`) où plusieurs crans affichent 0 ; les nombres sont des valeurs observées, pas des bornes théoriques.
- **Cadrage** : la carte se cale sur les limites des géométries reçues ; sélectionner un quartier (liste ou clic) cadre sur son polygone ; le bouton « Recentrer sur la ville » du sélecteur recadre sur l'ensemble des géométries chargées **et remet la sélection à zéro** (paramètre `neighborhood` retiré de l'URL) ; sans géométrie chargée, il ne fait rien plutôt que de voler vers une vue mondiale. La ville vient de `GET /api/v1/cities` (`features/metrics/use-city.ts`) : `selectDefaultCity` retient Istanbul par son code de plaque (`DEFAULT_CITY_PLATE_CODE = 34`, réglage d'affichage, pas logique métier) et retombe sur la première ville publiée. `City.center` (`{ longitude, latitude }`, centroïde de la province publié par l'API) donne le centre initial de la carte au zoom 10 : la carte ne s'ouvre plus sur le monde, elle est montée quand le centre est connu (pas de recréation de l'instance). Aucun centre de ville n'est codé en dur. Une erreur de `/cities` remonte comme état d'erreur des vues Carte et Données, et « Réessayer » recharge la ville puis la vue. L'instance MapLibre n'est pas recréée : le premier cadrage est instantané, les suivants (sélection, recentrage) animent la caméra sur 700 ms (instantané si `prefers-reduced-motion`). Le cadrage n'est pas réappliqué lors d'un changement de thème.
- **Sélection et URL** : le paramètre `neighborhood` stocke l'**id** du mahalle (entier positif validé et borné dans `app/url-state.ts`), jamais son nom. Carte, chat et vue Données partagent cet id : les résultats d'exemple portent le `neighborhoodId` de leur mahalle officiel (`Moda` → `Caferağa`, `Yeldeğirmeni` → `Rasimpaşa`). Un id inconnu n'affiche aucune sélection ; des mahalles homonymes dans deux ilçe restent distinguables.
- **Sélecteur « Aller à un quartier »** : le popup natif n'est pas animable ; c'est le contrôle qui répond. Pendant l'ouverture (`select:open`), le chevron pivote à 180° et la bordure prend `--action`, sur 160 ms `--ease-out` ; `prefers-reduced-motion` supprime la transition et applique l'état instantanément.
- **Unité** : `metric.unit` reste la valeur canonique du contrat (`people/km²`). L'affichage passe par `features/metrics/metric-presentation.ts` (`localizedUnit`), qui associe les unités connues à des chaînes fbtee (`habitants/km²`, `people/km²`, `kişi/km²`, `نسمة/كم²`) ; une unité inconnue est affichée brute, sans traduction inventée.
- Trois niveaux de zoom : districts, mahalles, lieux. La couleur des quartiers est pilotée par `feature-state` : changer de couche ne recrée pas les couches. A2 ne rend que le niveau mahalle ; aucun producteur de lieux (POI) n'existe encore, donc le zoom fin laisse parler le fond de carte au lieu d'inventer des points.
- Rampe de scores à **une seule teinte** (clarté croissante), valeur manquante en gris avec motif distinct ; la couleur n'est jamais le seul porteur d'information (libellé, valeur, rang numéroté).
- Une valeur héritée du district (`quality_flag = inherited`) est étiquetée « valeur du district ».
- **Fiche de quartier** : `GET /api/v1/neighborhoods/{id}/metrics` renvoie toutes les métriques du quartier, sans nom ni unité ; la fiche les joint aux définitions de `GET /api/v1/metrics` (`neighborhood-metric-rows.ts`). Présentation choisie le 14/11/2026 après comparaison de cinq variantes : **liste compacte** (une ligne par métrique, valeur brute + unité, tout visible sans défiler), **filtre local** par nom de métrique (`filterNeighborhoodMetricRows`), **jauge de position normalisée** sous chaque ligne et **provenance dépliable** (catégorie, source, date d'observation, période, valeur normalisée sur 1). Pas de regroupement par catégorie : il coûtait trop de hauteur pour l'information apportée. La jauge porte `normalized` (0–1), jamais un score inventé, et la valeur normalisée est aussi écrite en texte pour l'accessibilité. Une métrique sans valeur s'affiche « pas de donnée », jamais un zéro.
- Une **vue liste** synchronisée avec la carte est toujours disponible (accessibilité, petits écrans).
- La lentille ne contient **aucun critère** (décision du 22 novembre 2026 : les critères n'existent que dans le matching, la personne ne les édite jamais) ; son groupe **« Catégories »** liste les catégories réellement publiées par `GET /api/v1/metrics` (traduites par `localizedCategory`, sinon brutes) et filtre la liste des métriques ; son groupe **« Métrique affichée »** choisit la métrique de la couche choroplèthe et écrit `sort`/`order` (même état que la vue Données). La métrique affichée reste toujours listée, même hors des catégories cochées, pour que le groupe ne perde jamais son état coché ; aucune catégorie cochée = toutes les métriques. Appliquer une catégorie anime la hauteur du champ des métriques et fait reparaître sa liste en fondu (180 ms de hauteur, 140 ms d'opacité, `--ease-out`) : les sections suivantes glissent au lieu de sauter. `prefers-reduced-motion` supprime le mouvement et ne garde qu'un fondu court. Les curseurs de poids viendront avec le classement du backend. « Fond de carte » et « Couches » ont été retirés le 16/11/2026 : le fond suit le thème (`VITE_BASEMAP_STYLE_URL` / `VITE_BASEMAP_DARK_STYLE_URL`) et aucune couche métro, parcs ou isochrone n'a de producteur ; ne les réintroduire qu'avec une source réelle. Son en-tête reste fixe : le panneau est `overflow-clip` et seul son contenu interne défile, pour qu'un focus sur un filtre ne déplace pas le panneau lui-même.
- Budgets : changement de couche < 100 ms sans requête réseau ; premier affichage < 2 s.
- Mobile : feuille basse à trois crans, zones tactiles ≥ 44 px, rien ne dépend du survol.

## Vue Données

- **Liste de classement, pas un tableau exhaustif** : une ligne par quartier, **une seule colonne de métrique** — la métrique triée, sinon `population_density` — et une action carte. Une deuxième colonne de contexte a été retirée le 20 novembre 2026 : deux valeurs côte à côte prêtaient à confusion et le détail complet vit sur la carte. La valeur brute, son unité et sa date restent dans l'en-tête, sauf sur écran compact où l'unité et la date sont masquées visuellement (l'unité reste lue par cellule, la date reste dans la liste des sources sous la table). Les onze métriques publiées se consultent dans la **fiche de quartier sur la carte** ; aucune ligne ne se déplie. Les sources et licences sont accessibles sous la table.
- Tri par colonne ou par le **sélecteur « Trier par »** de la barre d'outils, **état dans l'URL** (`sort`, `order`) donc partageable ; le tri est aussi le **choix de la métrique affichée sur la carte** (voir plus bas). Le sélecteur liste « Ordre alphabétique » puis **toutes les métriques publiées** par `GET /api/v1/metrics` ; choisir une métrique écrit le tri **meilleur d'abord** selon sa polarité (`descending` si `higher_is_better`, `ascending` si `lower_is_better`, `descending` si `neutral`) via `metric-sort-choice.ts`. Un troisième clic sur l'en-tête actif retire le tri : le tableau repasse à l'ordre alphabétique avec `population_density` en colonne et la carte à la densité de population. Valeur manquante : toujours en fin de tri, jamais un zéro.
- Le filtre texte (nom de quartier ou de district) est **local à la table** et ne va pas dans l'URL : il ne change pas la carte et n'a pas à survivre à un partage.
- Aucun critère n'est rappelé ni retirable dans cette vue (décision du 22 novembre 2026).
- La colonne « Correspondance » (indice du dernier tour du chat) **n'existe que si le chat a produit un résultat** ; il n'y a jamais de score global par défaut (règle de `../AGENTS.md`). Le résultat vient de `chat/turn`.
- Chaque ligne porte une **action carte** compacte (icône, `aria-label` « Voir sur la carte ») et le nom du quartier est lui aussi un lien vers la carte.
- La table affiche **50 quartiers par page** (pagination locale, jamais dans l'URL) ; le rang reste global (la page 2 commence au rang 51) et la navigation se fait par « Précédent / Suivant ». Changer de tri ou de recherche revient à la première page. **En dernière page, « Suivant » cède sa place à « Revenir au début »** (libellé court « Début » sur écran compact) : la fin de la liste n'est jamais une impasse, et aucun quatrième bouton permanent n'est ajouté. La pagination borne le rendu : les 964 mahalles d'Istanbul ne sont jamais toutes montées en même temps. Elle reste **locale** : une requête paginée côté API serait un changement de contrat pour un volume que le client tient sans difficulté. TanStack Table v9 réinitialiserait la page à chaque nouvelle identité du tableau de lignes (`autoResetPageIndex`, actif par défaut) : l'option est désactivée et la remise à zéro est **explicite** (`pageResetKey` sur tri, recherche et regroupement), sinon « Suivant » revient aussitôt à la page 1.
- Précision d'affichage maîtrisée : `8,2 cafés/km²`, pas `8,237491`.
- Implémentation : TanStack Table v9 (`features/data-view/data-table-view.tsx` pour l'assemblage et l'état de table, `data-table-columns.tsx` pour les colonnes, `data-table-grouping.ts` pour l'ordre groupé et les agrégats de district, `data-table-quality.ts` pour la qualité dominante par colonne, `data-table-toolbar.tsx` pour la recherche, le sélecteur de tri et les bascules, `metric-sort-choice.ts` pour la direction meilleur-d'abord, `data-table-pagination.tsx` pour la pagination, `data-table-sources.tsx` pour les sources, `metric-cell.tsx` pour une valeur) pour le tri et le filtrage, TanStack Query pour le chargement (`use-data-table.ts` → `data-table-client.ts`, qui lit `GET /metrics`, `GET /cities/{cityId}/metric-values` et `GET /cities/{cityId}/neighborhoods` avec les gardes de `features/metrics/metric-api-schema.ts`). Le rendu suit la **recette data-table de shadcn**, adaptée : primitives `components/ui/table.tsx` (`Table`, `TableHeader`, `TableBody`, `TableRow`, `TableHead`, `TableCell`, `TableCaption`, `data-slot`) et `components/ui/input.tsx` pour le filtre texte. Écarts assumés par rapport au code copié de shadcn : alignement et ornement portés par l'appelant (`text-start` / `text-end` logiques pour le RTL) au lieu de `text-left`, jetons de rôle du projet au lieu de `foreground` / `muted`, et pas de menu déroulant d'en-tête ni de sélecteur de taille de page (les primitives de menu ne sont pas installées ; la pagination reste fixe à 50). La table reste pilotée par le rendu (pas de `createTableHook`) ; seuls les composants dont l'état change souvent méritent un abonnement étroit.
- Les dérivations du tableau (lignes triées, `metricByKey`, colonnes, `sorting`) sont écrites **sans `useMemo`** : React Compiler mémoïse automatiquement ces valeurs. Ne pas réintroduire de `useMemo` manuel dans cette vue.
- La pagination change de page dans `startTransition` et le tableau est enveloppé dans `<ViewTransition default="none" update="table-update">` (API `react` 19.3) : le fondu entre deux pages vient du navigateur, pas d'une animation de lignes ; le CSS `::view-transition-*` de `index.css` fixe 160 ms et désactive l'animation sous `prefers-reduced-motion`.
- Une valeur positive plus petite que la précision d'affichage s'écrit `< 0,1`, jamais `0` : un quartier avec 0,03 lieu/km² ne doit pas se lire comme un quartier sans rien.
- Style visuel calqué sur le classement de [quartier.sh](https://www.quartier.sh/leaderboard) (16 novembre 2026) : tableau dense à rules horizontales fines, colonnes `#` et quartier collantes, colonne triée à peine teintée (`bg-action/[0.04]`) avec pastilles uniquement sur les trois premières valeurs et pastilles de rang claires. L'action « Voir sur la carte » est une icône discrète en fin de ligne. Aucune colonne « score global » n'est ajoutée : la colonne mise en évidence est la métrique brute choisie par `sort`. Typographie Geist avec chiffres tabulaires (`tabular-nums`), jamais `font-mono`.
- Regroupement par district activé par défaut (décision D1 du 17 novembre 2026, après prototype) : en-têtes de groupe avec nombre de quartiers et moyenne de la **première métrique visible** (la métrique triée, sinon la densité de population, cf. `visibleMetricKeys`), matérialisée par une fine barre relative au maximum du groupe ; la bascule ne reste ainsi jamais sans effet en l'absence de tri. Les deux bascules locales, **« Grouper par district »** et **« Moyenne du district »**, portent leur libellé explicite, une coche quand elles sont actives et un groupe `aria-label` « Affichage du tableau » ; elles pilotent ces deux affichages sans écrire dans l'URL. Le tri reste une seule métrique brute, le regroupement ne produit aucun score composite. Les lignes sont ordonnées par district puis par métrique dans `data-table-grouping.ts`, et la pagination reste locale à 50 lignes.
- Barre d'outils et pagination alignées sur les mesures du design de référence (18 novembre 2026) : contrôles de 36 px sur écran large et 44 px en compact (cible tactile), texte de contrôle en 14 px, libellés secondaires (« Trier par », compteur, position de page) en 12 px, rayon 8 px sur le champ de recherche et le sélecteur, bascules en pilule cohérentes avec `Button` (`size="sm"`), écarts de 8 px. Aucune couleur propre à la barre d'outils : uniquement les jetons de rôle existants.
- **Replier un district, jamais une ligne** : le chevron de l'en-tête de groupe porte `aria-expanded` / `aria-controls` et masque les lignes du district sans toucher aux rangs, à la moyenne ni au compteur du groupe ; le compteur « Quartiers affichés » suit. Il n'y a pas de ligne de détail par quartier : le détail complet vit dans la fiche de quartier sur la carte, pour ne pas dupliquer deux façons de lire la même donnée.
- **Une seule colonne de métrique, sur tous les formats** : la table montre la métrique triée (ou `population_density` par défaut) et rien d'autre, ce qui supprime le défilement horizontal. Les valeurs restent alignées en fin de ligne ; en compact, l'unité et la date sont masquées visuellement et le nom est tronqué avec une infobulle (`title`).
- La qualité d'une métrique est **uniforme par colonne** : la valeur dominante s'affiche une fois dans l'en-tête (`metricQualityLabel`) au lieu d'être répétée sous chaque valeur ; seule une valeur dont la qualité diffère de la dominante porte sa mention dans la cellule (`data-table-quality.ts`).

## Métrique affichée : un seul état, sans sélecteur d'en-tête

- Il n'y a **plus de sélecteur de métrique dans l'en-tête**. La métrique qui colore la carte est l'état d'URL `sort` (`sort=<clé>&order=<asc|desc>`), écrit par trois commandes seulement :
  - la vue Données, en cliquant l'en-tête d'une colonne de métrique (le tri et la carte changent ensemble ; un troisième clic retire `sort` et `order`) ;
  - la vue Données, avec le sélecteur **« Trier par »** de la barre d'outils (« Ordre alphabétique » retire `sort` et `order`) ;
  - la lentille de la carte, groupe « Métrique affichée », en choisissant une métrique dans la liste de `GET /api/v1/metrics`.
- Sans `sort`, la carte retombe sur `population_density` (constante partagée `DEFAULT_METRIC_KEY` dans `features/metrics/default-metric.ts`), le tableau garde son ordre alphabétique par nom localisé avec la densité de population en colonne, et les moyennes de district portent sur cette même métrique. La lentille affiche alors la densité de population comme métrique courante.
- Le choix ne crée **aucun classement composite** : il sélectionne une seule métrique brute, ce qui reste conforme à la règle « pas de meilleur quartier universel ».
- Changer de métrique fait fondre la couleur des polygones sur **220 ms** (`--ease-out`) : `choropleth-recolor.ts` conserve la valeur normalisée précédente dans `previousNormalized` et interpole les deux ramps dans l'expression `fill-color`, sans retesseler la géométrie à chaque image. Une sélection rapide interrompt la transition en cours et repart de la couleur affichée ; `prefers-reduced-motion` applique la couleur finale immédiatement.

## Graphiques

TanStack Charts est pré-alpha : version épinglée, tout l'usage dans `features/charts`, API vérifiée dans la documentation de **la version installée** avant chaque usage. Les graphiques expliquent ce que montre la carte (contributions, comparaison) ; ils ne remplacent pas la carte.

## Design : jetons par rôle

Les composants ne contiennent **aucune couleur en dur** : ils utilisent des jetons nommés par **rôle** (`--color-text`, `--color-surface`, `--color-action`, `--color-accent`…). **Onze thèmes** dérivés de combinaisons précises de `colors.json` (Sanzo Wada) sur fonds blanc/noir — clairs : Moda (défaut), Güneş, Lale, Gül, Sabah, Kandil, Çarşı, Yeditepe ; sombres : Fener, Sis, Gece — chacun un jeu complet de jetons, catalogués avec leurs contrastes dans `../docs/product-direction.md` §3. Le sélecteur (`app/theme-switcher.tsx`) affiche nom + pastilles d'aperçu via `--preview-bg` / `--preview-action` / `--preview-highlight` (blocs `[data-theme-preview]` dans `themes.css`, valeurs hors thème actif). Ids de thème : `ALL_THEME_NAMES` dans `app/theme.ts` — toute nouvelle paire `[data-theme]` / `[data-theme-preview]` doit y être ajoutée (avec son nom dans `THEME_DISPLAY_NAMES` du même fichier). Les valeurs hex viennent du fichier `colors.json` de Sanzo Wada ; ne pas en inventer. Contraste minimal : 4,5 pour le texte courant, 3 pour les grands éléments. Une couleur d'accent claire (ex. Sulpher Yellow, Seashell Pink) ne sert **jamais** de texte : uniquement en aplat avec libellé sombre.

**Profondeur** : les cartes et panneaux portent les jetons d'ombre en couches `--elevated` / `--elevated-hover` (utilités `shadow-elevated`, `shadow-elevated-hover`) plutôt que des bordures ; les commandes (champs, chips, légende) gardent `--border` à 3:1. Le grain de film (tuile SVG 200 px dans `index.css`, `--grain-image`) est **quasi invisible** (`--grain-opacity: 0,04`) : un réglage unique, jamais une texture marquée — sans `mix-blend-mode` (annulé sur blanc/noir purs) et jamais sur un conteneur défilant (le `::after` défilerait avec le contenu).

**Mouvement** : une seule courbe, `--ease-out` (`cubic-bezier(0.23, 1, 0.32, 1)`, déclarée dans `index.css`), et des durées courtes — 160 ms pour l'apparition et la disparition d'un panneau (les boutons gardent 200 ms, leur retour au toucher étant porté par `:active`, donc immédiat). Un panneau flottant est **ancré** à son déclencheur : classes `anchored-panel` (origine au coin de fin de ligne) et `anchored-panel-origin-start` (panneaux de la carte, origine au coin de début de ligne, celle qui regarde les commandes), toutes deux inversées en RTL. L'état ouvert vit dans `data-open`, le panneau **reste monté** et passe `inert` quand il est fermé : la sortie est animée par le même chemin que l'entrée (Apple : un panneau qui entre d'un côté ressort du même côté), les commandes fermées sortent de l'ordre de tabulation, et l'état interne (cases cochées de la lentille, sélection d'un sélecteur) survit à la fermeture. Les deux menus de l'en-tête partagent `app/header-menu.tsx` (fermeture au clic extérieur sur `pointerdown`, couvre le tactile ; Échap rend le focus au déclencheur). `prefers-reduced-motion` : fondu court sans échelle ; `prefers-reduced-transparency` : surfaces pleines sans flou.

**Images** : passer par `components/ui/feathered-image.tsx` (`FeatheredImage`) plutôt qu'un `<img>` nu. Il combine un skeleton à sheen pendant le chargement, un reveal `blur-[6px]` → net en 500 ms, et une lisière organique (masque SVG turbulence + flou, `--feathered-image-mask` dans `index.css`) qui fait fondre le bord de l'image dans le fond — CSS pur, jamais de WebGL ; transitions neutralisées sous `prefers-reduced-motion`.

Sur les thèmes clairs, revérifier à chaque palette que le premier cran de la rampe reste discernable sur le fond de Positron (les crans actuels vont de 1,23 à 1,9 sur blanc : contour sur les polygones obligatoire ; à retester sur la vraie carte).

## Styles et variantes (tailwind-variants)

- Composants à variantes avec `tv` ; `slots` pour les composants à plusieurs parties ; types de props avec `VariantProps`.
- Résolution des conflits de classes : selon la documentation consultée, la build par défaut s'en charge sans installer `tailwind-merge`. **À confirmer pour la version épinglée** avant de s'en remettre à ce comportement ; ne pas ajouter `tailwind-merge` sans l'accord de l'humain.
- Pas de concaténation manuelle de chaînes de classes pour exprimer des variantes.

## Interface et textes

- **Langues** : français (langue source — les textes source sont en français dans le code), anglais, turc, arabe. Commutateur dans l'en-tête (`app/language-switcher.tsx`) ; `lang` et `dir` (RTL pour l'arabe) gérés par `app/locale-context.tsx` ; choix mémorisé dans `localStorage` (clé `locale:v1`) et restauré au chargement (`LocaleContext.preload()` dans `main.tsx`, avant le premier rendu).
- **Police** : Geist Variable (`@fontsource-variable/geist`, OFL 1.1), importée dans `index.css` et exposée par `--font-sans`. Remplace Plus Jakarta Sans le 17 novembre 2026. Aucune autre police n'est chargée depuis un CDN.
- **Aucun texte en dur** : tout passe par fbtee — `<fbt desc="…">` dans le JSX, `fbt()` pour les textes construits en fonction, `fbs()` pour les attributs (`placeholder`, `aria-label`). `desc` est le contexte du traducteur et doit être écrit.
- **Noms propres non traduits** (données brutes, pas de catalogue) : noms de thèmes (`THEME_DISPLAY_NAMES` dans `app/theme.ts`), noms de quartiers et de districts, noms de fonds de carte (Positron, Liberty…), crédits photo, nom de marque de la source de données.
- **Workflow de traduction** : après tout ajout ou changement de texte, relancer `mise i18n` (collect + compile). Les fichiers `translations/*.json` sont édités à la main (le champ `status: "new"` des nouvelles chaînes est retiré une fois traduit). `source_strings.json`, `.enum_manifest.json` et `src/translations/*.json` sont **générés et commités** (clone fraîche buildable sans étape supplémentaire) — jamais édités à la main ; c'est un écart assumé à la recommandation fbtee (qui suggère de les ignorer) pour garder le build reproductible hors CI.
- Chaque valeur affichée porte son unité, sa date et sa source quand l'utilisateur le demande.
- Les indicateurs de risque (séisme, inondation) ne sont jamais présentés comme des garanties.
- Attribution OpenStreetMap, du fond de carte et des fournisseurs toujours visible.
- Accessibilité : navigation clavier des quartiers, libellés, focus visible, couleur jamais seule.

## Style TypeScript

- Mode strict ; pas de `any` ; pas d'assertions de type en chaîne ; pas d'assertion non nulle (`!`).
- Unions discriminées pour les états (chargement, erreur, donnée) et pour les commandes de carte.
- Décoder les données externes **une seule fois à la frontière** (zod) ; les fonctions internes reçoivent des types nommés. Les schémas des réponses API vivent dans `features/metrics/metric-api-schema.ts` : chacun porte un `satisfies z.ZodType<TypeGénéré>` qui le synchronise avec `src/generated/api.d.ts`, et `getApiJson({ path, schema, signal })` parse et jette une `ApiRequestError({ code: "invalid_response" })` en cas d'écart. L'URL est validée avec zod dans `features/criteria/criteria-url.ts` et `app/url-state.ts` (valeurs invalides ignorées, jamais d'exception).
- Un seul objet en paramètre quand une fonction a plusieurs arguments ; noms descriptifs sans abréviation.
- N'exporter que ce qui a un usage externe ; pas de barrel files ; supprimer le code inutilisé.
- Pas de commentaires par défaut (voir `../AGENTS.md`).
- Ne pas propager (`spread`) un objet de transport dans un objet de sortie : énumérer les champs.

## Tests

- Vitest + Testing Library ; **pas de bibliothèque de mocking**. MSW : décision ouverte (`../docs/product.md`) ; en attendant, tester contre les vraies implémentations ou une implémentation de remplacement réelle de l'API.
- Tests de propriétés (fast-check) : aller-retour de l'encodage des critères dans l'URL ; validation des `actions[]` (jamais d'exécution d'une action invalide) ; tri du tableau (stable, total). `fast-check` n'est pas installé : en attendant, l'aller-retour est couvert par des cas explicites (`features/criteria/criteria-url.test.ts`, `app/url-state.test.ts`).
- Locales : `src/app/locale-context.test.tsx` charge les vrais catalogues compilés (en, tr, ar) et vérifie le rendu de textes visibles ; `src/app/app-shell.test.tsx` vérifie le rendu de la coque sans provider (langue source, déterministe). Aucun mock du runtime fbtee.
- La coque `AppShell` est **présentational** (`view`, `onNavigate`, `children`) pour rester rendable en SSR sans DOM : le routeur vit dans `app/router.tsx` / `app/routes.tsx`, jamais dans `main.tsx` ni dans les vues. Tester le contrat d'URL dans `app/url-state.ts` plutôt que le câblage du routeur.
- Déboguer avec `vp test run <chemin/complet.test.ts>` ; suite complète une seule fois avant le résumé final.

## Commandes

```bash
vp install
vp dev
vp check                      # format + lint (+ types si `typeCheck` est activé dans `lint.options`)
vp check --fix
vp test run <chemin/complet.test.ts>
vp test
vp build
vp run generate:api             # régénère src/generated/api.d.ts depuis ../backend/openapi/openapi.v1.json

# Traductions (depuis la racine : mise i18n ; depuis frontend/) :
vp exec fbtee collect --src src --include-default-strings=false   # collecte les chaînes source
vp exec fbtee prepare-translations --source-strings source_strings.json --output-dir translations --locales en tr ar  # prépare les nouvelles chaînes (status: new)
# éditer translations/{en,tr,ar}.json (traduire les chaînes new, retirer leur status)
vp exec fbtee translate --source-strings source_strings.json --translations "translations/*.json" --output-dir src/translations  # compile les catalogues runtime
```

## Définition de « terminé » (frontend)

1. `vp check` et `vp test` passent, une seule fois avant le résumé final.
2. Types régénérés si le contrat a changé ; aucun fichier de `generated/` édité à la main.
3. Aucune couleur en dur, aucun texte en dur (fbtee), aucun barrel file ; chaînes traduites dans `translations/*.json` et `mise i18n` relancé.
4. La carte et la vue Données fonctionnent **sans IA** ; le chat affiche l'état « IA indisponible », garde ses suggestions cliquables et celles-ci produisent un résultat sans modèle.
5. Budgets de performance respectés ; attribution visible.
