import { test } from "@e2e-dev/web";
import { expect } from "e2e";
import {
  makeTestEmail,
  makeTestPassword,
  readConfirmationLink,
} from "./helpers/account-session.ts";

test("créer un compte et confirmer son adresse", async ({ app, browser, screen }) => {
  const email = makeTestEmail("signup");
  const password = makeTestPassword();

  await app.open("/signup");
  await screen.getByLabel("Adresse électronique").fill(email);
  await screen.getByLabel("Nom affiché").fill("Utilisateur E2E");
  await screen.getByLabel("Mot de passe").fill(password);
  await screen.getByRole("button", "Créer mon compte").tap();
  await expect(screen.getByText("Vérifie ta boîte")).toBeVisible();

  const link = readConfirmationLink(email);
  const confirmation = new URL(link);
  await app.open(`/confirm-email${confirmation.search}`);
  await expect(screen.getByText("Adresse confirmée")).toBeVisible();

  await screen.getByRole("button", "Aller à la connexion").tap();
  await expect(browser).toHaveURL(/\/login$/);
  await screen.getByLabel("Adresse électronique").fill(email);
  await screen.getByLabel("Mot de passe").fill(password);
  await screen.getByRole("main").getByRole("button", "Se connecter").tap();
  await expect(browser).toHaveURL(/\/$/);

  await screen.getByRole("button", "Utilisateur E2E").tap();
  const accountMenu = screen.getByRole("group", "Compte");
  await expect(accountMenu.getByRole("button", "Favoris")).toBeVisible();
  await expect(accountMenu.getByRole("button", "Se déconnecter")).toBeVisible();

  await accountMenu.getByRole("button", "Se déconnecter").tap();
  await expect(screen.getByRole("button", "Se connecter").first()).toBeVisible();
});
