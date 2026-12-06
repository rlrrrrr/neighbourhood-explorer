# End-to-end testing tracker

Branch: `test/e2e-setup`. Suite: `e2e` (`e2e@0.26.1`, `@e2e-dev/web@0.17.2`) in `frontend/`.

Goal: run a set of classic user flows, then keep automated only the flows that fail or carry regression risk.

## Commands

```bash
# from frontend/
vp exec e2e run                        # full suite
vp exec e2e run tests/<file>.e2e.ts    # one scenario
vp exec e2e doctor                     # local prerequisites
E2E_TELEMETRY_DISABLED=1 ...           # disable telemetry for a run
```

API must answer on `http://127.0.0.1:5080` (PostGIS loaded, `GET /api/v1/health`). The dev frontend is started by the e2e config (`app.command`, `reuseExisting: true`). Project checks: `vp check` + `vp test`.

## Conventions

- Deterministic only: `test`/`expect`, semantic locators, **no model call, no key, no `agent`**.
- **No hardcoded neighborhood id.** `Fatih Mahallesi · Çatalca` (name · district), `neighborhood=\d+`, dynamic `neighborhood=${id}`; a scenario must pick a neighborhood that actually exists on the restored database.
- Nothing is committed.

## Scenarios

| # | Flow | File | Status | Note |
|---|---|---|---|---|
| 0 | Smoke test (home, locale, imports) | `tests/00-smoke.e2e.ts` | Green | |
| 1 | Explore the map (lens, selection, card, recenter) | `tests/01-explorer-la-carte.e2e.ts` | Green | also checks **no `metric-values` request** on metric change (`browser.route`) |
| 2 | Search a neighborhood in natural language | `tests/02-chercher-un-quartier.e2e.ts` | Green | adapts to `GET /api/v1/health`: `ai` ready/warming → full matching + "Voir sur la carte"; otherwise `role="alert"` + "Réessayer" + map still usable |
| 3 | Compare values in Data | `tests/03-comparer-des-valeurs.e2e.ts` | Green | unique neighborhood `Burgazada Mahallesi`, `order=desc`, 50/page, `51`, `Précédent`; no search term in URL |
| 4 | Read reviews then trends | `tests/04-lire-avis-et-tendances.e2e.ts` | Green | "Avis du quartier", `/trending`, `Score :`, "Voir sur la carte"; needs a published review + non-empty `/trending` |
| 5 | Create account + confirm email | `tests/05-creer-un-compte.e2e.ts` | Green (after A1 fix) | `/signup` → `data/outbox` → `/confirm-email` → login → account menu → logout; CSRF fixed |
| 6 | Save anonymous favorite, find it after login | `tests/06-enregistrer-un-favori.e2e.ts` | Green | `localStorage` `favorites:local:v1`; merged after login; **A2 fixed**; widget "Favoris"; remove; `neighborhood=${id}` |
| 7 | Publish, edit, delete own review | `tests/07-publier-un-avis.e2e.ts` | Green (after A1 fix) | `PUT`/`DELETE` + CSRF; `4 / 5`, ≤280 chars, "Publier"/"Mettre à jour"/"Supprimer cet avis"; **no admin deletion** |
| 8 | Share a link, restore view | `tests/08-partager-un-lien.e2e.ts` | Green | `neighborhood`, `sort`, `order`, `criteria` restored after `reload`; `Retirer ce critère`; dynamic `id` |
| 9 | Administer accounts | `tests/09-administrer-les-comptes.e2e.ts` | Green (access control) + A4 | non-admin refused ("Cette page est réservée aux administrateurs."); admin part only if `E2E_ADMIN_EMAIL`/`E2E_ADMIN_PASSWORD`; **no deletion** encoded |
| 10 | Mobile flow | `tests/10-parcours-mobile.e2e.ts` | Green | `setViewport(390×844)`, top nav, no horizontal overflow, selection, favorite; dynamic `id` |

## Anomalies

**A1 — `GET /api/v1/auth/csrf` returned 500. FIXED.**
`CookieSecurePolicy.Always` outside `Development` (`backend/src/Api/Program.cs`) made `DefaultAntiforgery.CheckSSLConfig` throw on HTTP; affects `ne.session` + `ne.csrf` and every `POST` under `AntiforgeryFilter`. Fix: `CookieSecurePolicy.Always` → **`CookieSecurePolicy.SameAsRequest`** for both. `GET /csrf` → 200; scenarios 5/6/7/9; `dotnet test` (196+178); `dotnet format --verify-no-changes`. In production over HTTPS the cookies stay `Secure`; **`ForwardedHeaders` / `X-Forwarded-Proto` required** behind a reverse proxy.

**A2 — Favorite didn't toggle in the current session. FIXED.**
`localIds` re-read from `localStorage` during render + `refreshLocalIds(+1)`; with React Compiler `localIds` is memoized. Fix (`favorite-button.tsx`): `useState(() => readLocalFavoriteIds())` + `setLocalIds`. `saved = session ? remoteSaved : localIds.includes(targetId)`. `aria-pressed` + "Enregistré". `favorite-button.test.tsx` + `vp check` + `vp test`. Login merge (`syncLocalFavorites`) not regressed.

**A3 — Homonymous neighborhoods.** `Fatih Mahallesi` exists in multiple districts (original id 59 Arnavutköy + id 341 Çatalca; on a restored database e.g. id 1345 Çatalca). Ordering varies by sort metric. Selector `name · district`. No id hardcoded. `getByRole` name matching is exact (full string, case-sensitive).

**A4 — Admin.** `ADMIN_EMAILS` was **documented in `.env.example` but not wired** in `docker-compose.yml` api `environment`. **Added** `ADMIN_EMAILS: ${ADMIN_EMAILS:-}` passthrough. `admin@example.com` tried: `ADMIN_EMAILS=admin@example.com`, restart api, register `admin@example.com`, confirm, login → `isAdmin`, `role=admin`, `/admin/users` `"Comptes"` + `"Compte actuel"` + `Admin`, non-admin refusal hidden. Scenario 9: non-admin refusal verified; admin branch verified with `E2E_ADMIN_EMAIL=admin@example.com` + `E2E_ADMIN_PASSWORD` (password **not** recorded). `DELETE /api/v1/admin/users/{id}` (permanent) **not** encoded; no deletion tested on foreign data. Without `ADMIN_EMAILS`, no admin exists.

**A5 — Works without AI.** Map, Data, search, reviews, trends, accounts never call the model; only `/chat/turn` + `/ai/jobs/*`. `AI_ENABLED=false` → `503 ai_disabled`, chat stays shown + "Réessayer". Scenario 2 covers both. No external quota service added.

**A6 — API shape.** `/api/v1/me` is API-only. `GET /api/v1/cities` returns no `id`, `cityId` = `plateCode` (34). `POST /api/v1/compare` mapped but not called by frontend; `POST /api/v1/match` internal via `chat/turn`.

## Selectors (e2e 0.26.1)

- `screen.getByRole(role, name)`: name = **exact** full string (case-sensitive) or `RegExp`. `pressed` / `checked` are `getByRole` options. No `screen.locator()`; `browser.locator(css)` last resort. `.filter({ hasText })`, `.first()`, `.nth()`, `.or()`.
- `await expect(locator)...` (async); `expect(value)...` incl. `toBeOK`, `toMatchSchema` (**sync**); `.not`; `expect.poll`. `browser.route`, `browser.url()`, `reload`, `setViewport`, `evaluate`. No `.resolves`.
- No `data-testid` in app; semantic (`role`, `aria-label`, `aria-pressed`, `aria-current`, ids `chat-command`, `neighborhood-select`, `login-*`, `signup-*`). Nav uses `aria-current`, not `aria-pressed`.
- Account menu (`HeaderMenu`): trigger has **no `aria-label="Compte"`**; accessible name = `session.displayName`; panel is `role="group" aria-label="Compte"`. Open by display name, scope inside `getByRole("group","Compte")`.
- `/login`: two "Se connecter" buttons (header + form); scope `screen.getByRole("main").getByRole("button","Se connecter")`.
- `e2e@0.26.1`: no `telemetry` key; `assertionTimeout` not `expect.timeout`; `app.command.reuseExisting` not `app.reuseExisting`; `screen.locator` absent.
- French UI (`locale: 'fr'`); source strings French.

## Environment / restoration

Stack `neighborhood-explorer` (`docker compose down && up -d`, reset `explorer`, restart, rebuild api). `GET /api/v1/health` = `{"database":"ok","ai":"disabled"}`. `POSTGRES_PASSWORD` not modified; `.env` not committed; no secret printed or added; temporary resources removed.

**Original data is not guaranteed restored.** `docker compose down` keeps named volumes but anonymous volumes of removed containers are removed; scanned retained pg volumes (`neighborhood-explorer_pgdata`, `etl-local-fresh_pgdata`, `backstage_db-data`). Only `neighborhood-explorer_pgdata` is remounted; `name: neighborhood-explorer`. Original snapshot (`id=341`, populated `"Review"`, `/trending`, original `ai`, `ADMIN_EMAILS`, original env of `ai`) was **not reproducible from retained volumes**; no snapshot taken beforehand. Observed on restored db: `admin_area` ~1004, `cities/34/neighborhoods` 964, `Fatih Mahallesi · Çatalca` present (e.g. id 1345, **id=341 absent**), `ai=disabled`. Scenarios do not require `id=341`. `/trending` becomes non-empty once a review is published. To restore original data: remount original volume, or **re-run ETL** (`docker compose --profile etl run --rm etl`, `data/raw`), re-enable original AI, restart api, verify `GET /api/v1/health`. `mise exec dotnet` for backend (SDK 9.0.319).

## Not committed

All changes are working-tree only on `test/e2e-setup`.
