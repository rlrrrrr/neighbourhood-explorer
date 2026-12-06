# AGENTS.md

Application web d'exploration des quartiers (*mahalle*) de Turquie, démarrée sur Istanbul.

## Contexte du projet

Projet **étudiant, non commercial, non destiné à être maintenu à long terme**. Conséquences :

- **La rigueur technique reste entière** : qualité du code, tests, sécurité, reproductibilité des données, provenance, explicabilité. « C'est un projet étudiant » n'est jamais une excuse pour bâcler.
- **Seul l'aspect commercial est relâché** : pas de monétisation, pas de SLA, pas de montée en charge, pas d'achat de licence commerciale, pas d'optimisation de coûts d'exploitation. Ne pas bâtir de fonctionnalité pour un usage commercial.
- **Les obligations légales restent** même sans but commercial : attribution OpenStreetMap et des fournisseurs, respect des conditions d'utilisation des API et des licences de données, vie privée (KVKK/RGPD).
- Périmètre réduit : pas de microservices, pas de sur-ingénierie, pas d'anticipation de maintenance sur plusieurs années. Une dépendance jeune (ex. pré-alpha) est acceptable si sa version est épinglée et son usage isolé.

**La carte est le produit.** On ne construit pas un dashboard : la carte est la lentille qui donne un sens à la donnée, les métriques et graphiques servent à expliquer ce qu'on voit dessus. L'application a trois vues (Chat, Carte, Données) dont le chat produit un résultat de correspondance (quartiers, pourcentages, raisons : la personne n'édite jamais de critères) ; chaque résultat se projette sur la carte (« Voir sur la carte »). Voir `docs/product-direction.md`.

## État livré (décembre 2026 — le code fait foi)

- **Carte et Données** sont les deux vues réellement alimentées par PostGIS : villes, géométries des mahalles, onze métriques publiées, filtres, tri, fiche de quartier et sélection partagée dans l'URL (`neighborhood`). Le chat reste une vitrine à données d'exemple ; CLEF, le matching, la comparaison, les isochrones et les lieux ne sont pas encore des fonctionnalités livrées.
- **Avis et Tendances** :
  - Tout visiteur (connecté ou non) peut lire les avis d'un mahalle (`GET /api/v1/neighborhoods/{id}/reviews`) depuis la vue **Données** (action « Voir les avis » par ligne ouvrant le panneau d'avis) et depuis la vue **Carte** (bouton **« Avis »** à côté de « La lentille », affichant les avis du quartier sélectionné et les options actives de la lentille).
  - Un membre connecté peut publier ou modifier son avis (note 1 à 5, jusqu'à 3 tags, texte ≤ 280 caractères) via `PUT /api/v1/neighborhoods/{id}/reviews` (avec CSRF). L'auteur ou un administrateur (`admin`) peut supprimer un avis (`DELETE /api/v1/neighborhoods/{id}/reviews/{reviewId}` ou `DELETE /api/v1/admin/reviews/{reviewId}`).
  - La vue **Tendances** (`/trending`, dans l'en-tête) classe les mahalles selon leurs avis (`GET /api/v1/trending`, score bayésien `reviews-v1`) avec lien direct « Voir sur la carte ».
- **Comptes** : inscription avec confirmation par courrier simulé, connexion/déconnexion par cookie `ne.session`, CSRF sur les écritures, profil `/me`, et administration des comptes (`/admin/users`) réservée au rôle `admin`.
- **Favoris** : depuis la fiche d'un mahalle sélectionné sur la carte, « Enregistrer » écrit dans `localStorage` pour un visiteur anonyme, ou appelle `PUT /api/v1/me/favorites/neighborhood/{targetId}` pour un membre connecté. Les favoris locaux sont fusionnés dès qu'une session apparaît, y compris après un rechargement. L'étoile de l'en-tête ouvre un widget ancré qui liste les favoris : chacun peut être retiré ou rouvert sur la carte avec `?neighborhood=<id>` ; seule l'entrée « Favoris » du menu du compte mène à `/favorites`. Le `targetId` est l'`admin_area.id` du mahalle, le même identifiant que celui de la carte, des métriques et de la fiche détaillée ; il n'y a plus de catalogue de test figé.
- **Persistance** : les favoris sont dans la table `"Favorite"` (`(UserId, TargetType, TargetId)` + `CreatedAt`) et les avis dans la table `"Review"` (`Id`, `UserId`, `TargetType`, `TargetId`, `Rating`, `Tags`, `Body`, `IsVisible`, `CreatedAt`, `UpdatedAt`, contrainte unique `(UserId, TargetType, TargetId)`). Le nom et l'ilce affichés sont résolus à la lecture depuis `admin_area`.
- **Contrat** : `backend/openapi/openapi.v1.json` décrit les endpoints réellement mappés (géographie, métriques, santé, auth, profil, favoris, avis, tendances, administration). Les types frontend sont générés dans `frontend/src/generated/` ; `mise.toml` porte les raccourcis pratiques (`mise start`, `mise check`, `mise i18n`), `vp` restant obligatoire pour toute tâche frontend.

## Où lire quoi

| Tu travailles sur… | Lis d'abord |
|---|---|
| Le frontend (`frontend/`) | `frontend/AGENTS.md` (contient un résumé du contrat backend) |
| Le backend, l'ETL, la base (`backend/`) | `backend/AGENTS.md` |
| Vision, UX, phases, décisions ouvertes | `docs/product.md` |
| Direction validée : trois vues, carte, palette, rôle de CLEF | `docs/product-direction.md` |
| Score de matching | `docs/matching.md` |
| CLEF-Flash : format, rôle dans le matching, exécution | `docs/clef.md` |
| Jugements : de la phrase à des quartiers (méthode de l'article, décisions du 22 au 25 novembre) | `docs/judgments.md` |
| Docker, services, CI, hébergement | `docs/infrastructure.md` |
| Isochrones (« quartier à 10 min ») | `docs/isochrones.md` |
| Données, sources, licences, métriques | `docs/data.md` |
| Sources open data d'Istanbul par métrique | `docs/data-istanbul.md` |
| Ordre de travail de l'ETL (étapes, contrôles, ce qu'il ne faut pas faire) | `docs/etl-work-order.md` |
| Comptes, avis, suggestions de lieux, favoris, tendances d'audience | `docs/accounts.md` |
| Stratégie de test, invariants, vérification formelle | `docs/verification.md` |

Plusieurs documents listés ci-dessus décrivent la cible produit et ne sont pas présents dans le checkout (`docs/` est ignoré par Git) : `product.md`, `product-direction.md`, `matching.md`, `clef.md`, `infrastructure.md`, `isochrones.md`, `data.md`, `data-istanbul.md`, `etl-work-order.md`, `verification.md`. Pour l'état réel, lire le code, `README.md`, ce fichier, les `AGENTS.md` de sous-projets et `docs/accounts.md`.

Si ce fichier et un sous-fichier se contredisent, le sous-fichier le plus proche du code modifié gagne. Signale la contradiction.

## Règles non négociables

**Toujours**
- Faire de la carte la destination de toute donnée : chaque résultat (chat, classement, fiche) a un accès « Voir sur la carte » ; dans la vue Carte, elle reste visible et dominante.
- Faire fonctionner la carte, les métriques, la comparaison et la navigation **sans IA et sans GPU**. L'IA (CLEF) est un **composant du produit** (décidé le 22 novembre 2026) : le chat et le matching en dépendent ; son indisponibilité est un cas de panne géré (état affiché, bouton « Réessayer »), pas un mode de fonctionnement.
- Documenter la provenance de chaque donnée : source, méthodologie, licence, date, transformation, normalisation (voir `docs/data.md`).
- Rendre les calculs reproductibles et exécutés hors du chemin utilisateur (ETL → PostGIS → API).
- Séparer valeur brute et valeur normalisée, et conserver la date d'observation.
- Garder le domaine générique : ne jamais coder Istanbul « en dur » dans la logique métier.
- Rendre le score explicable : poids explicites, contributions par critère.
- **Le modèle juge, le code décide.** CLEF ne répond qu'à de petites questions fermées sur le texte (une question = un jugement) ; faits, seuils, règles, combinaison et classement sont du code. Aucune donnée qui change n'est recopiée dans un énoncé (`docs/judgments.md`).

**Jamais**
- Dépendre d'un modèle d'IA, d'une API payante ou d'un service externe pour afficher la carte.
- Laisser le modèle calculer un score, trouver un nom de lieu, écrire une phrase ou poser une question large qui cache plusieurs jugements.
- Afficher un « meilleur quartier » universel ou un score global arbitraire.
- Afficher une précision artificielle (`8.2 cafés/km²`, pas `8.237491`).
- Présenter les indicateurs de risque (séisme, inondation…) comme des garanties de sécurité.
- Commiter un secret (clé API, token, mot de passe). Utiliser des variables d'environnement et `.env.example`.
- Construire des interactions entre utilisateurs : messagerie, abonnements, commentaires, contenu publié par les utilisateurs. Autorisés : les formes de consommation (fil *Explorer*, classements calculés, tendances issues des données, sélection locale, partage par lien) et le chat avec CLEF, qui n'est pas une messagerie. Comptes, favoris, avis, suggestions de lieux et tendances d'audience : phase ultérieure, décisions dans `docs/accounts.md` ; la messagerie, les abonnements et les commentaires restent exclus.
- Créer 50 métriques avant d'avoir une bonne UX : MVP = 11 métriques (`docs/data.md`).

**Arbitrage** : en cas de conflit entre sophistication technique et expérience utilisateur, choisir l'expérience et la simplicité.

## Hiérarchie administrative (important)

En Turquie : `province (il)` > `district (ilçe)` > `quartier (mahalle)`.
Kadıköy est un **ilçe** ; Moda est un **mahalle**. Le modèle de données gère les niveaux explicitement (voir `backend/AGENTS.md`). Les exemples de la doc qui parlent de « quartier Kadıköy » sont des raccourcis.

## Structure du dépôt

```
/
├── AGENTS.md
├── docker-compose.yml          # db + api ; profil "etl" (frontend lancé avec vp en local ; le modèle CLEF est hébergé sur une autre instance)
├── docker-compose.remote.yml   # surcharge : API/ETL sur la base distante
├── scripts/                    # choix de la base (locale ou distante), lancement Compose et ETL
├── .env.example
├── data/                       # raw/ processed/ normalized/ (ETL), hors Git sauf manifestes
├── docs/                       # documentation produit et technique
├── benchmarks/                 # benchmarks séparés (ex. benchmarks/clef/)
├── frontend/                   # React + TypeScript + Vite+  (voir frontend/AGENTS.md)
└── backend/                    # ASP.NET Core + PostGIS      (voir backend/AGENTS.md)
    ├── openapi/                # contrat d'API versionné (source de vérité)
    ├── src/
    └── tests/
```

## Commandes

À ajuster au scaffold réel ; mettre ce bloc à jour dès qu'une commande change. **Utiliser Vite+ (`vp`) pour tout le frontend** ; ne pas appeler `pnpm`/`npm`/`vite`/`vitest` directement pour ces tâches.

```bash
# Infrastructure (PostgreSQL + PostGIS + API)
docker compose up                      # base Docker locale
scripts/compose-up.sh                  # base locale ou distante selon DATABASE_TARGET (.env)
scripts/run-etl.sh <source>            # ingestion sur la base retenue
bash scripts/database-target.sh        # affiche la cible retenue (sans mot de passe)
python benchmarks/clef/smoke-test.py     # test minimal de /v1/systemone sur le serveur CLEF distant (CLEF_URL = son adresse)

# Frontend (depuis frontend/)
vp install
vp dev                                # serveur de dev
vp check                              # format + lint (+ types si `typeCheck` est activé dans `lint.options` de vite.config.ts)
vp check --fix                        # corrige ce qui peut l'être
vp test run <chemin/complet.test.ts>   # un seul fichier, une exécution (voir « Tests »)
vp test                               # toute la suite
vp build                              # build de production

# Backend (depuis backend/)
dotnet build
dotnet test
dotnet format --verify-no-changes
```

## Budgets de performance (testables)

- Changement de métrique sur la carte : **< 100 ms** (sans requête réseau si les données sont déjà chargées).
- Premier affichage de la carte : **< 2 s** sur connexion standard.
- Pas de requête réseau à chaque `mousemove` ; debounce sur les sliders.
- Réponse API de lecture (métriques, quartiers) : **< 300 ms** p95 en local.

## Définition de « terminé »

Une tâche est terminée quand :
1. les vérifications finales passent **une fois, avant le résumé final** (pas après chaque modification) : `vp test` et `vp check` (frontend) ; `dotnet test` et `dotnet format --verify-no-changes` (backend) ;
2. les tests couvrent le comportement ajouté, et tout bug corrigé a un test de non-régression ;
3. aucune donnée ni secret n'a été ajouté sans provenance / sans `.env.example` ;
4. le contrat d'API (`backend/openapi/`) est à jour si l'API a changé, et le frontend a régénéré ses types ;
5. la documentation concernée (`docs/`, `AGENTS.md`) est mise à jour ;
6. la carte, les métriques et la navigation fonctionnent sans IA et sans GPU ; le chat reste utilisable dans l'état « IA indisponible ».

## Autonomie

**Tu peux faire seul** : créer des fichiers dans une feature existante, ajouter des tests, refactorer à l'intérieur d'une feature, corriger des bugs, mettre à jour la doc.

**Demande avant de** :
- ajouter une dépendance (npm ou NuGet) ;
- créer ou modifier une migration de base de données ;
- modifier le contrat d'API de façon incompatible ;
- ajouter une source de données (vérifier sa licence) ;
- brancher un service externe à quota (isochrones, IA) ;
- modifier les seuils ou formules de matching (`docs/matching.md`) ;
- supprimer des données ;
- introduire de la vérification formelle (voir `docs/verification.md`).

## Réponses et retours à l'utilisateur

### Questions ouvertes : « la suite ? », « autre chose ? »

Quand l'utilisateur termine une tâche par une invite ouverte (« next steps ? », « anything else ? », « something else ? », « anything remaining ? », « what's next ? », ou en français « la suite ? », « autre chose ? », « il reste quoi ? »), c'est une vraie invitation à proposer des **améliorations, refactorings, tests, docs ou cas limites** qui valent la peine. Les regrouper **tous dans un seul message**, jamais un par un.

Quand il demande « des questions ? » ou « besoin de quelque chose de ma part ? » : rassembler toutes les inconnues en suspens et les poser dans **un seul message groupé**. Si une question peut être résolue en explorant le code, le faire plutôt que de la poser. S'il n'y a rien : « Nothing else — all good. »

### Format des sections

Quand tu proposes du travail, demandes un retour ou présentes des changements :

- Utiliser des éléments **indexés** pour que l'utilisateur réponde précisément : `1`, `2`, `3` dans une seule section ; `A1`, `A2`, `B1` s'il y a plusieurs sections.
- Mettre les changements terminés ou proposés sous une section **`SHOWCASE`** clairement nommée.
- Ajouter une section **`FEEDBACK NEEDED`** uniquement quand une vraie question ou décision est nécessaire. Toutes les questions y vont, indexées, séparées de `SHOWCASE`. Omettre la section s'il n'y a pas de question.

## Investigation et frontières

- Préférer le **code local au domaine** aux fourre-tout génériques. Ne créer du code partagé que lorsque plusieurs appelants réels ont une sémantique ou un invariant stable en commun, et le placer à la frontière de domaine existante la plus étroite.
- **Bibliothèque inconnue** : identifier la version installée et vérifier l'API exacte dans la documentation officielle de **cette version** avant d'implémenter. Particulièrement pour TanStack Charts (pré-alpha), mapcn, Vite+.
- **Artefacts générés** (schémas, migrations, clients générés, snapshots) : sortie dérivée. Modifier la source de vérité, régénérer, inspecter le diff, valider le résultat. Ne jamais éditer à la main un fichier généré pour masquer un problème de source.
- **Base de données** : investiguer d'abord **en lecture seule** : schéma, index, contraintes, données représentatives bornées, plans de requête, avant de toucher au code de base de données ou aux migrations.
- **Comportement navigateur/runtime** : investiguer sur l'application qui tourne. Corréler les étapes de reproduction avec erreurs console, requêtes réseau, état du DOM et styles calculés, au lieu de se fier à la seule lecture du code.
- **Bugs** : reproduire avant de corriger, énoncer une hypothèse de cause racine falsifiable, ajouter un test de non-régression.
- **Revue de sécurité** de chaque changement : autorisation, validation des entrées, injection, exposition de secrets, fuite de données sensibles, exécution de processus dangereuse, risque lié aux dépendances. Ne jamais afficher de valeurs sensibles pendant l'investigation.
- **Preuves de validation compactes** : lancer la commande utile la plus étroite, conserver les journaux complets dans un fichier si nécessaire, signaler les échecs nouveaux séparément des échecs déjà connus.
- **Observabilité structurée** à la frontière du cas d'usage / de l'unité de travail : champs typés, identifiants de corrélation, charges bornées, masquage des données sensibles. Pas d'événements d'audit en double ; pas de journalisation au niveau des adaptateurs qui brouille la responsabilité.
- **Données externes** : décoder **une seule fois à la frontière** ; les API internes manipulent des types nommés et validés.
- Éviter les assertions en chaîne, les contrats larges `object`/`unknown`, et les assertions sur du JSON de réponse brut.
- Ne pas propager (`spread`) des lignes de base de données ou des données de transport contrôlées par l'appelant dans les objets de sortie : énumérer les champs qui franchissent la frontière.

## Tests (règles communes)

- **Éviter les mocks : tester l'implémentation réelle.** Pas de bibliothèque de mocking. Pour les seules frontières externes non déterministes ou à quota (modèle d'IA, fournisseur d'isochrones), utiliser une **implémentation de remplacement réelle de l'interface** (`FakeJudgmentModel`, `FakeIsochroneProvider`) qui renvoie des données déterministes, jamais un mock de comportement.
- **Déboguer en lançant un seul fichier**, pas toute la suite. Utiliser le chemin complet et `vp test run <fichier>` (une exécution, sans mode watch) pour un retour rapide ; ajouter `.only` pour isoler un test en échec (le retirer avant de terminer).
- Lancer la suite complète et les vérifications **une seule fois avant le résumé final**.
- Voir `docs/verification.md` pour les invariants et les tests de propriétés.

## Style de code commun

- **Pas de commentaires par défaut.** Un commentaire n'est ajouté que si le *pourquoi* n'est pas évident.
- Commentaires inacceptables : ceux qui répètent ce que fait le code, le code commenté, les commentaires évidents, les commentaires à la place d'un bon nommage. Si un commentaire est nécessaire pour expliquer *ce que* fait le code, **refactorer** : le code doit se documenter lui-même.
- Noms de variables **descriptifs**, pas d'abréviations.
- Supprimer le code inutilisé, éviter la répétition.
- Éviter les arguments multiples : préférer un **objet unique** en paramètre.
- N'exporter que ce qui est destiné à un usage externe.
- Les règles propres à TypeScript sont dans `frontend/AGENTS.md`, celles de C# dans `backend/AGENTS.md`.

## Conventions

- Code et identifiants : **anglais**. Documentation : français.
- Noms de fichiers explicites : le nom dit ce que contient le fichier. Pas de `utils`, `helpers`, `common`, `misc`. Casse : **kebab-case côté frontend**, convention C# (PascalCase) côté backend.
- Commits : [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `test:`, `refactor:`).
- Simple > astucieux. Données reproductibles > données manuelles. Méthodologie explicite > score mystérieux.
