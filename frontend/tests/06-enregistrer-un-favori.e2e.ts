import { test } from "@e2e-dev/web";
import { expect } from "e2e";
import {
  makeTestEmail,
  makeTestPassword,
  readConfirmationLink,
} from "./helpers/account-session.ts";

test("enregistrer un favori anonyme puis le retrouver après connexion", async ({
  app,
  browser,
  screen,
}) => {
  await app.open("/map");
  await screen
    .getByLabel("Aller à un quartier")
    .selectOption({ label: "Fatih Mahallesi · Çatalca" });
  await expect(browser).toHaveURL(/neighborhood=\d+/);
  const savedNeighborhoodId = new URL(await browser.url()).searchParams.get("neighborhood") ?? "";
  expect(savedNeighborhoodId).not.toBe("");

  await screen.getByRole("button", "Enregistrer").tap();
  const savedIds = await browser.evaluate(() => window.localStorage.getItem("favorites:local:v1"));
  expect(savedIds ?? "").toContain(savedNeighborhoodId);

  const email = makeTestEmail("favorite");
  const password = makeTestPassword();

  await app.open("/signup");
  await screen.getByLabel("Adresse électronique").fill(email);
  await screen.getByLabel("Nom affiché").fill("Favori E2E");
  await screen.getByLabel("Mot de passe").fill(password);
  await screen.getByRole("button", "Créer mon compte").tap();
  await expect(screen.getByText("Vérifie ta boîte")).toBeVisible();

  const confirmation = new URL(readConfirmationLink(email));
  await app.open(`/confirm-email${confirmation.search}`);
  await expect(screen.getByText("Adresse confirmée")).toBeVisible();

  await app.open("/login");
  await screen.getByLabel("Adresse électronique").fill(email);
  await screen.getByLabel("Mot de passe").fill(password);
  await screen.getByRole("main").getByRole("button", "Se connecter").tap();
  await expect(browser).toHaveURL(/\/$/);

  await screen.getByRole("button", "Favoris").first().tap();
  await expect(screen.getByText("Fatih Mahallesi").first()).toBeVisible();
  await screen.getByRole("button", "Voir sur la carte").first().tap();
  await expect(browser).toHaveURL(/\/map\?/);
  expect(await browser.url()).toMatch(new RegExp(`neighborhood=${savedNeighborhoodId}\\b`));
});
