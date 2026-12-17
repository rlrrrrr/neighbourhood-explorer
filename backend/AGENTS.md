# backend/AGENTS.md

Backend de l'explorateur de quartiers : API, données, matching, ETL. Lis aussi `../AGENTS.md`, `../docs/data.md`, `../docs/matching.md`, `../docs/clef.md`, `../docs/isochrones.md`, `../docs/infrastructure.md`, `../docs/verification.md`.

Ce fichier décrit **tout ce que le backend doit fournir**. Le frontend (`../frontend/AGENTS.md`) en dépend : le contrat d'API est la frontière entre les deux.

## Responsabilités

- Entités géographiques (hiérarchie administrative), métriques, sources de données.
- Normalisation, scores, classements, matching, comparaison, tendances.
- Isochrones (via un fournisseur externe, derrière une abstraction).
- Lecture du langage naturel par jugements de CLEF, derrière une abstraction (`docs/judgments.md`).
- Ingestion et calculs lourds **hors du chemin utilisateur** (ETL).

Le backend est la **seule** source de logique métier. Le frontend n'implémente jamais de score ni de normalisation.

## Stack

C#, ASP.NET Core (API REST), EF Core là où il est pertinent (requêtes spatiales complexes : SQL/Npgsql + NetTopologySuite si plus simple), PostgreSQL + PostGIS, xUnit, FsCheck (tests de propriétés), Testcontainers (tests d'intégration avec PostGIS réel).

## Organisation : un dossier par feature

```
backend/
├── openapi/openapi.v1.json         # contrat versionné, source de vérité
├── src/
│   ├── Api/                        # démarrage, DI, middleware, ProblemDetails
│   ├── Features/
│   │   ├── Geography/              # villes, districts, quartiers, GeoJSON
│   │   ├── Metrics/                # définitions, valeurs, normalisation
│   │   ├── Matching/               # scoring pur + endpoint /match
│   │   ├── Comparison/
│   │   ├── Isochrones/             # IIsochroneProvider + cache + précalcul
│   │   ├── PreferenceParsing/      # questions, interprétation, IJudgmentModel + implémentations (docs/clef.md)
│   │   ├── Accounts/               # Identity, profil, favoris, j'aime (docs/accounts.md)
│   │   ├── Reviews/                # avis et modération (ReviewModeration, tâche de fond)
│   │   ├── Places/                 # pins community, file de validation, places/map, places/zone, photo
│   │   └── Trending/               # événements anonymes, popularité, tendances hors ligne
│   ├── Etl/                        # application console d'ingestion (voir docs/data.md)
│   └── Infrastructure/             # DbContext, migrations, HTTP clients
└── tests/
```

Règles : noms de fichiers explicites (`NeighborhoodScoreCalculator.cs`, `MatchRequestValidator.cs`), un type principal par fichier, pas de `Utils`/`Helpers`/`Common`. Le **cœur de scoring et de normalisation est du code pur** (aucune dépendance à la base, au réseau, à l'horloge, à l'aléatoire) pour être testable par propriétés.

## Modèle de données

La hiérarchie administrative turque est gérée **explicitement** : `province (il)` > `district (ilçe)` > `neighborhood (mahalle)`.

```
AdminArea
---------
id, parent_id, level (province | district | neighborhood), country_code,
name, official_name, official_code (nullable), geometry, display_geometry (nullable), centroid, valid_from, valid_to

`display_geometry` : contour destiné à la carte (province = union de ses ilçe, sans les eaux de la limite officielle ; mahalle = géométrie simplifiée par l'ETL) ; l'API expose `COALESCE(display_geometry, geometry)`, la géométrie officielle reste la référence pour les contrôles.

Les tables dérivées (`metric_value`, `worldpop_neighborhood_sum`, `worldpop_district_coefficient`, `staging_ibb_buildings_2017`) référencent `admin_area` avec `ON DELETE CASCADE` : réimporter les limites administratives efface les valeurs dérivées devenues obsolètes, sans bloquer sur une clé étrangère.

La vue matérialisée des dernières valeurs n'est pas retenue : à 964 mahalles, la dernière valeur par couple (métrique, mahalle) se lit avec l'index `(metric_id, admin_area_id, observed_at DESC)` et évite un `REFRESH` à maintenir. La requête `metric-values` part des métriques et utilise un `CROSS JOIN LATERAL … ORDER BY observed_at DESC LIMIT 1` (mesuré à p95 233 ms pour deux métriques, voir `../docs/infrastructure.md`). La normalisation percentile est calculée en C# (`PercentileRank`), pas en SQL, et testée contre `PERCENT_RANK()` pour les jeux sans zéro ; sur une métrique où des quartiers valent exactement `0` (vie nocturne), la version `percentile-v2` épingle les zéros à `0` et classe les positifs entre eux (`1/k` pour le plus petit, `1` pour le plus grand).

MetricDefinition
----------------
id, key (unique), category, unit,
native_level (province | district | neighborhood : niveau où la source publie la valeur),
polarity (higher_is_better | lower_is_better | neutral),
normalization_method, normalization_version, display_precision, source_id

MetricTranslation      -- textes par langue (fr, en ; tr = bêta)
-----------------
metric_id, locale, name, description,
subject (complément de phrase utilisé dans les questions de CLEF, voir ../docs/clef.md)
PK (metric_id, locale)

MetricValue            -- source de vérité (format EAV)
-----------
admin_area_id, metric_id, observed_at, raw_value, normalized_value,
quality_flag (ok | estimated | stale | low_coverage | inherited), computed_at
PK (admin_area_id, metric_id, observed_at)

DataSource
----------
id, name, organization, url, license, attribution_text, methodology,
retrieved_at, source_version

UserPreferenceProfile   -- phase 3, séparé des métriques
InteractionEvent        -- anonyme, pour trending (voir « Vie privée »)
```

Règles :
- `raw_value` et `normalized_value` sont **deux colonnes distinctes** et ne se mélangent jamais. `raw_value` est affiché (avec unité) ; `normalized_value` (0..1, percentile par défaut) sert au score. La méthode est versionnée (`normalization_version`).
- **Le format EAV est la source de vérité, pas le format de lecture.** Pour servir la carte, créer une vue matérialisée `neighborhood_metric_latest` (dernière observation par quartier et métrique) et un payload compact `metric-values` par ville, rafraîchis par l'ETL.
- Contraintes en base (CHECK, FK, UNIQUE) pour tout ce qui peut l'être : `normalized_value BETWEEN 0 AND 1`, géométries valides (`ST_IsValid`), `level` cohérent avec le parent.
- `inherited` : la source ne publie qu'au niveau `native_level` (ex. district) ; les mahalles en dessous reçoivent la valeur du parent. Le frontend l'affiche comme « valeur du district », jamais comme une mesure du mahalle. Sources et métriques concernées : `../docs/data-istanbul.md`.
- Toute migration est revue par l'humain (voir `../AGENTS.md`).
- Les préférences utilisateur et les interactions sociales ne se mélangent pas aux métriques.

## Contrat d'API (v1)

REST versionné, JSON, **OpenAPI à jour dans `openapi/openapi.v1.json`**. Le frontend génère ses types depuis ce fichier.

Règles transverses :
- Erreurs : `application/problem+json` (RFC 9457) avec un `code` stable.
- Pagination pour toute liste non bornée (`limit`, `cursor`).
- Lecture : `ETag` + `Cache-Control` ; les endpoints de métriques et de géométrie sont cacheables.
- Les erreurs « fonctionnalité indisponible » (IA off, quota isochrone épuisé, base injoignable) renvoient `503` avec `code` explicite (`ai_disabled`, `ai_unavailable`, `ai_busy`, `isochrone_quota_exceeded`, `database_unavailable`), jamais `500`. Les échecs qui surviennent **pendant** une tâche d'IA (`ai_timeout`, `ai_unavailable`, `not_a_neighborhood_request`, `internal`) ne sont pas des erreurs HTTP : `GET /ai/jobs/{jobId}` répond `200` avec `status: "failed"` et `error: { code }` (`../docs/clef.md`, « Mode asynchrone »). Seules les erreurs détectées avant de déposer la tâche sont des réponses HTTP : `503 ai_disabled | ai_unavailable | ai_busy`, `422 invalid_text`, `409 job_already_running`.
- Aucun endpoint ne dépend de l'IA sauf `/chat/turn` et `/ai/jobs/*`.

| Endpoint | Rôle |
|---|---|
| `GET /api/v1/cities` | Villes disponibles, avec `center` (`{ longitude, latitude }`, centroïde de la province) pour le cadrage initial de la carte |
| `GET /api/v1/cities/{cityId}/neighborhoods` | GeoJSON `application/geo+json` des mahalles avec `COALESCE(display_geometry, geometry)`, `ETag` + `Cache-Control: max-age=86400` |
| `GET /api/v1/metrics` | Définitions de métriques + source + date |
| `GET /api/v1/cities/{cityId}/metric-values?metrics=a,b` | `{ metricKey: { neighborhoodId: { raw, normalized, qualityFlag } } }` compact |
| `GET /api/v1/neighborhoods/{id}` | Détail (hiérarchie, géométrie complète, centroïde) |
| `GET /api/v1/neighborhoods/{id}/metrics` | Toutes les métriques du quartier, avec date et source |
| `POST /api/v1/compare` | 2 à 4 `neighborhoodIds` → tableau de métriques |
| `POST /api/v1/match` | Préférences → classement **expliqué** (voir ci-dessous) ; **interne** : jamais appelé par le client (décision du 22 novembre 2026) |
| `POST /api/v1/chat/turn` | Le chat (CLEF est un composant du produit, décidé le 22 novembre 2026) : `{sessionId,text,locale,mapContext,clientRequestId,suggestionKey}` où `mapContext = { "cityId": 34 }` (entier ; **aucune autre clé acceptée**, validation stricte ; la ville sert au matcher de noms et au moteur, rien n'en est copié dans l'état envoyé au modèle) → `202 { jobId, status, queuePosition }` ; le résultat `{message, actions[], matches, reference, coverage}` arrive par `GET /ai/jobs/{jobId}`. `message` est composé par **gabarits** à partir de résultats calculés ; `actions[]` = commandes typées de carte (`ask`, `showMatches`, `openCard`, `fitBounds`). Réutilise le pipeline de lecture (`PreferenceQuestionCatalog`, `PreferenceAnswerInterpreter`, `NeighborhoodNameMatcher`) ; mêmes erreurs `ai_*` |
| `GET /api/v1/ai/jobs/{jobId}` | Suivi d'une tâche d'IA (polling toutes les 2 s, pas de SSE) : `{status, stage, queuePosition, result?, error?: { code }}` ; `404 job_not_found` après redémarrage ou expiration (30 min) |
| `DELETE /api/v1/ai/jobs/{jobId}` | Annule la tâche ; interrompt la requête en cours vers CLEF |
| `GET /api/v1/neighborhoods/{id}/isochrone?minutes=&mode=` | Isochrone précalculée + comptage de POI |
| `POST /api/v1/isochrones` | Isochrone pour un point arbitraire (cache + quota) |
| `GET /api/v1/trending` | Tendances des quartiers classés selon leurs avis (`reviews-v1`) |
| `GET /api/v1/neighborhoods/{id}/reviews`, `PUT`, `DELETE /{reviewId}` | Avis publics par quartier, publication (membre connecté, CSRF), suppression (auteur ou `admin`, CSRF) |
| `DELETE /api/v1/admin/reviews/{reviewId}` | Suppression d'un avis par un administrateur (`admin`, CSRF) |
| `POST /api/v1/events` | Événement anonyme (avec consentement) |
| `GET /api/v1/health` | Santé (base, version des données, `ai: disabled \| warming \| ready \| unavailable \| unauthorized`) |
| `GET /api/v1/admin/users?limit=` | Liste des comptes (rôle `admin`, 100 par défaut, 200 au plus, plus récents d'abord) |
| `DELETE /api/v1/admin/users/{userId}` | Suppression définitive d'un compte (`admin`, anti-falsification, refus de son propre compte) |

`display_geometry` des mahalles est précalculé par l'ETL (`ST_SimplifyPreserveTopology(geometry, 0.0005)`, ≈55 m) : l'API sert cette colonne, jamais une simplification à la volée. Chaque valeur de métrique expose `qualityFlag` (`ok | estimated | stale | low_coverage | inherited`) ; `inherited` signifie que la valeur vient du district et doit être étiquetée comme telle côté frontend.

`POST /api/v1/match` (forme, détail dans `../docs/matching.md`) :

```jsonc
// requête
{
  "cityId": 34,
  "preferences": [
    { "metricKey": "transport_accessibility", "weight": 0.9, "target": "high" },
    { "metricKey": "housing_affordability",   "weight": 1.0, "target": "high" },
    { "metricKey": "noise",                   "weight": 0.6, "target": "low"  }
  ],
  "limit": 20
}
// réponse
{
  "results": [{
    "neighborhoodId": 123,
    "score": 0.94,
    "coverage": 0.92,
    "contributions": [
      { "metricKey": "transport_accessibility", "contribution": 0.31, "normalized": 0.97 }
    ],
    "strengths": ["transport_accessibility"],
    "weaknesses": ["housing_affordability"]
  }],
  "methodVersion": "match-v1"
}
```

Le moteur renvoie des **contributions par critère** : l'explication est calculée, jamais inventée par un modèle.

## Comptes, avis, pins (phases 4a à 4e)

Spécification complète dans `../docs/accounts.md` ; ce fichier n'en garde que les règles qui s'imposent au code.
- ASP.NET Core Identity, cookie de session ; `FakeEmailSender` ; utilisateurs de démonstration (`is_demo`) refusés en production.
- `Review.is_visible` est la **seule** colonne que le public lit. `ReviewModeration` (et `PlaceModeration`) : **append-only**, une ligne par décision, écrite dans la même transaction que `is_visible`.
- Pins : un pin `pending` n'apparaît jamais dans `places/map`, `places/zone`, les tendances ni la popularité d'autrui ; l'envoi est **idempotent** (`clientId`) ; le quota de 5 pins est contrôlé à l'envoi (`409`), sans jamais supprimer le pin local de l'auteur ; une modification d'un pin publié est visible aussitôt, CLEF la re-lit en fond et l'administrateur peut la masquer.
- `places/map` : zones = tuiles Web Mercator au zoom `min(zoom + 2, 18)` (clé `z/x/y`), `leader` = lieu de popularité maximale (égalité : `community` publié avant OSM, puis identifiant) ; `places/zone/{zoneKey}` renvoie tous les lieux de la zone, triés de la même façon, paginés.
- `Place.popularity` : `3 × j'aime + 4 × avis visibles` (l'enregistrement n'y entre pas), personnes distinctes, comptes vérifiés, **hors ligne** (jamais dans une requête utilisateur) ; n'entre jamais dans le matching.
- Dépendances de l'ETL : accord donné le 18 octobre 2026 pour la liste de `../docs/dependencies.md` ; lire la licence de chaque paquet avant de l'ajouter et la consigner.
- Photo d'un pin : une seule, réencodée côté serveur, EXIF supprimé, contenu reconnu ; **aucune bibliothèque d'image ajoutée sans l'accord de l'humain** (licence à valider).
- Administrateur : le rôle Identity `admin` est créé au démarrage et attribué aux adresses de `ADMIN_EMAILS` (séparées par des virgules, comparaison insensible à la casse) ainsi qu'à l'inscription si l'adresse y figure. `GET /api/v1/me` et la connexion renvoient `isAdmin`. La suppression d'un compte par un administrateur est **définitive** (`UserManager.DeleteAsync` : profil, favoris, rôles et jetons en cascade) ; supprimer son propre compte renvoie `409 cannot_delete_self`, une cible inconnue `404 user_not_found`. L'action est journalisée avec l'identifiant de l'administrateur et celui du compte retiré.

## Matching

Détails dans `../docs/matching.md`. Points impératifs pour l'implémentation :
- Fonction pure `ScoreNeighborhoods(preferences, metricValues) -> results`.
- Poids explicites ; les poids sont renormalisés (somme = 1) avant le calcul.
- Valeurs manquantes : le critère est **exclu** pour ce quartier et les poids restants sont renormalisés ; `coverage` est renvoyé ; sous un seuil de couverture le quartier est signalé, pas masqué silencieusement.
- Tri total et déterministe : `score` décroissant, puis `isPartial` après, puis `coverage` décroissant, puis `neighborhoodId` croissant. `match-v1`. **Filtre `isPartial` quand `housing_price_per_m2` est scorable** (`target != any`, `weight > 0`).
- Le moteur ne connaît ni l'IA, ni la base, ni HTTP.

## IA (CLEF-Flash) : un composant du produit

CLEF-Flash est un **modèle de jugement** (le fournisseur dit « decision model ») : il reçoit un état structuré (`message`, `locale`, `previous`, voir `docs/judgments.md`) et des questions typées en langage naturel, et renvoie des probabilités ; il **ne génère pas de texte**. Détail complet (format, questions, interprétation, exécution) dans `../docs/clef.md`.

```csharp
public interface IJudgmentModel
{
    Task<JudgmentAnswers> JudgeAsync(JudgmentRequest request, CancellationToken cancellationToken);
}
```

L'interface est générique ; la logique « préférences » vit dans trois composants **purs** : `PreferenceQuestionCatalog`, `PreferenceAnswerInterpreter` (`preferences-v5`) et `NeighborhoodNameMatcher`. Implémentations : `FakeJudgmentModel` (par défaut en dev et tests, règles déterministes, mêmes formes de réponse), `ClefLlamaServerJudgmentModel` (HTTP vers `llama-server`, `/v1/systemone`).

Règles :
- **La sortie d'un modèle est une entrée non fiable.** La valider (zod côté front, schémas stricts ici) : clés connues dans `MetricDefinition`, bornes, pas de doublon. Invalide → `ProblemDetails`, jamais de correction silencieuse.
- **`housing_price_per_m2`.** Métrique d'affichage et, en `preferences-v5`, métrique scorable : ajoutée au `MetricCatalog` (`le prix de vente au m²`) ; CLEF peut émettre `explicit__housing_price_per_m2`, `wish__housing_price_per_m2`, `adjustment__housing_price_per_m2`. `housing_price_per_m2` `lower_is_better` ; `wish` `find`→`high`, `avoid`→`low`. **`gate__mentions_unsupported_price` est conservée mais `notCovered price` n'est ajouté que si `gate__mentions_unsupported_price` ≥ `UnsupportedTopic` ET aucune `MatchPreference` `housing_price_per_m2` scorable.** Le prix de vente au m² est couvert ; loyer/budget/abordabilité autres restent non couverts.
- Le texte de l'utilisateur est non fiable (injection de prompt) : il n'entre que dans l'état du modèle, qui ne renvoie que des probabilités sur **nos** questions ; le modèle ne déclenche aucune action et n'écrit aucune phrase. Les messages du chat viennent de **gabarits**.
- Délais et file : voir `../docs/clef.md` (« Mode asynchrone ») : `AI_REQUEST_TIMEOUT_SECONDS` 120 par requête vers CLEF, `AI_JOB_TIMEOUT_SECONDS` 180 par tâche, `AI_QUEUE_CAPACITY` 3 en attente (une requête à la fois vers `llama-server`), sinon `503 ai_busy`. L'ancien budget de 10 s n'existe plus ; le chat est borné par sa file, pas par un limiteur par IP (`../docs/infrastructure.md`) ; texte jamais journalisé en production ; sonde `health` au démarrage puis toutes les 30 s quand le modèle est distant ; `GET /health` indique `ai: disabled | warming | ready | unavailable | unauthorized`.
- État de session : `ConcurrentDictionary<sessionId, SessionMemory>` en mémoire, une entrée par session. `SessionMemory` = le dernier `understood` (`metricKey`, `target`), **sans texte** ; même rétention que les tâches (1800 s), rafraîchie à chaque tour réussi, écrite seulement quand la tâche finit en `done`. `sessionId` est fourni par le client, validé (forme, longueur), jamais dérivé du texte ; absent ou expiré = premier tour.
- Tâches d'IA : une seule tâche de chat active à la fois (`409 job_already_running`) ; trois requêtes vers CLEF de 20 questions au plus ; magasin de tâches en mémoire, résultat gardé 30 minutes ; délai explicite sur le `HttpClient` (le défaut de .NET est 100 s) ; détail dans `../docs/clef.md` (« Mode asynchrone »).
- `AI_ENABLED=false` : `/chat/turn` renvoie `503 ai_disabled`, **sauf une suggestion connue** (`suggestionKey` : `calm`, `cafes`, `metro`) qui passe par le moteur avec des critères prédéfinis, sans modèle ; tout le reste fonctionne, **modération comprise** (avis publiés sans contrôle, motif `ai_unavailable`, voir `../docs/accounts.md` §4).
- **Modération (phase 4b)** : tâche de fond `BackgroundService`, un élément à la fois, `MODERATION_TIMEOUT_SECONDS = 180`, attente de 30 s si la file est vide et de 60 s si CLEF est absent ; le chat passe avant. Avis : publier d'abord, re-modérer ensuite. **Pins : CLEF ne publie ni ne refuse jamais** ; il classe la file de l'administrateur.
- CLEF-Flash local est mesuré, pas supposé rapide (médiane 42 s, requête de modération environ 78 s sur la machine de test) : voir `../docs/clef.md` « Mesures ». Profil Docker `ai` uniquement.

## Isochrones

**Reporté le 11 novembre 2026** : rapport coût/pertinence défavorable, les densités déjà calculées suffisent (décision dans `../docs/isochrones.md`). Les endpoints et le dossier `Isochrones/` ci-dessus restent la cible **si la fonctionnalité est rouverte** ; ne rien implémenter sans décision explicite.

Pas de serveur de routage auto-hébergé : on s'appuierait sur un **service hébergé** derrière `IIsochroneProvider`. Stratégie complète (précalcul, cache, quotas, repli) dans `../docs/isochrones.md`.

## Données et ETL

Détails dans `../docs/data.md`. Impératifs :
- Chaque source a un manifeste (source, version, date de téléchargement, licence, étapes, sortie) ; dossiers `raw/` → `processed/` → `normalized/`.
- ETL reproductible : même entrée → même sortie ; aucune modification manuelle de dataset sans transformation versionnée.
- Aucune métrique sans `DataSource` renseignée (licence et attribution comprises).
- Les calculs lourds (densités, accessibilité, entropie d'usage du sol, isochrones précalculées) vivent dans l'ETL, jamais dans une requête utilisateur.
- TÜİK ADNKS : la table `tuik_adnks_totals` (39 ilçe + `TR100`) est une **référence de contrôle** et, pour `population_density` uniquement, la référence de recalage des sommes WorldPop par ilçe (décision du 31 octobre 2026, implémentée le 5 novembre 2026). Elle n'est jamais exposée comme métrique ; `TUIK_API_KEY` est lue à l'exécution et n'est jamais journalisée.
- WorldPop : le raster 2025 (CC BY 4.0) est importé dans `worldpop_raster`, la somme zonale est conservée dans `worldpop_neighborhood_sum`, le coefficient par ilçe dans `worldpop_district_coefficient`, et la métrique `population_density` est écrite dans `metric_value` avec `quality_flag = estimated`. La provenance (URL, version, année, licence, SHA-256) est dans le manifeste et le rapport de contrôle.

## Vie privée et sécurité

- Comptes facultatifs (voir `../docs/accounts.md`) : la lecture ne demande jamais de connexion. Les lieux enregistrés (bibliothèque privée) sont gardés sur l'appareil jusqu'à la connexion, puis fusionnés sans doublon.
- Trending : événements **anonymes** (type, identifiant de quartier, horodatage arrondi, identifiant de session aléatoire non persistant ni lié à une personne). Ne pas stocker d'adresse IP. Activer la collecte seulement avec consentement ; la loi turque KVKK s'applique aux utilisateurs en Turquie, le RGPD aux utilisateurs européens.
- Secrets uniquement par variables d'environnement ; `.env.example` à jour.
- CORS restreint ; limitation de débit par IP sur les routes d'authentification (`/auth/*`), les endpoints à quota (`/isochrones`) et la collecte (`/events`) ; le chat reste borné par sa file (voir `../docs/infrastructure.md`).

## Configuration

```
DATABASE_CONNECTION_STRING
ADMIN_EMAILS          # adresses du rôle admin, séparées par des virgules (vide = aucun administrateur)
TUIK_API_KEY          # clé d'API TÜİK (ETL uniquement ; vide = arrêt de la source tuik-adnks)
CORS_ALLOWED_ORIGIN   # origine frontend autorisée par CORS (Docker Compose : Cors__AllowedOrigins__0)
FORWARDED_HEADERS_KNOWN_PROXIES   # adresses IP des reverse proxies de confiance (séparées par des virgules, vide = loopback)
AI_ENABLED            # false par défaut
AI_PROVIDER           # fake | clef-server (serveur CLEF distant, voir AI_ENDPOINT)
AI_USERNAME / AI_PASSWORD   # authentification HTTP Basic du serveur CLEF (facultatives ; secrets : jamais dans le dépôt ni les journaux)
AI_ENDPOINT           # URL du serveur CLEF ; si AI_ENABLED=true et qu'elle est vide, l'API refuse de démarrer
AI_MODEL              # clef-flash
AI_REQUEST_TIMEOUT_SECONDS   # 120 par défaut : une requête vers CLEF (fixé sur le HttpClient)
AI_JOB_TIMEOUT_SECONDS       # 180 par défaut : une tâche entière
AI_QUEUE_CAPACITY            # 3 par défaut : tâches en attente
AI_JOB_RETENTION_SECONDS     # 1800 par défaut : conservation du résultat
MODERATION_ON_AI_UNAVAILABLE   # publish (défaut) | hold
MODERATION_TIMEOUT_SECONDS     # 180
ISOCHRONE_PROVIDER    # fake | geoapify | openrouteservice | valhalla
ISOCHRONE_API_KEY
ISOCHRONE_DAILY_BUDGET
```

Environnements : `Development` (doit rester extrêmement simple), `Test`, `Production`.

## Observabilité

Logs structurés, `GET /api/v1/health`, métriques de latence par endpoint. Journaliser la consommation du quota de l'API d'isochrones.

## Tests

Voir `../docs/verification.md` pour la stratégie complète.
- **Unitaires + propriétés (FsCheck)** sur le cœur pur : normalisation, scoring, validation des critères internes.
- **Intégration (Testcontainers + PostGIS)** : requêtes spatiales, contraintes, vues matérialisées.
- **Contrat** : l'API respecte `openapi.v1.json` (validation de schéma ; tests de propriétés sur l'API possibles avec Schemathesis).
- **IA** : `PreferenceQuestionCatalog`, `PreferenceAnswerInterpreter` et `NeighborhoodNameMatcher` testés par propriétés ; la suite par défaut utilise `FakeJudgmentModel`. Aucun test de la suite par défaut ne dépend d'un modèle local ou d'un service externe ; la validation sur le vrai serveur est un banc séparé (`../benchmarks/clef/`).
- **Isochrones** : toujours `FakeIsochroneProvider` dans les tests.

## Commandes

```bash
docker compose up                      # db + api
docker compose --profile etl run --rm etl <source>   # ingestion
dotnet build
dotnet test
dotnet format --verify-no-changes
dotnet run --project src/Etl -- <source>   # ingestion d'une source
```

## Définition de « terminé » (backend)

`dotnet test` et `dotnet format` passent ; OpenAPI à jour ; migration validée par l'humain ; provenance documentée ; calcul reproductible ; fonctionne avec `AI_ENABLED=false` et sans clé d'isochrones (`fake`).
