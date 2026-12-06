import { test } from "@e2e-dev/web";
import { expect } from "e2e";
import {
  adminCredentials,
  makeTestEmail,
  makeTestPassword,
  readConfirmationLink,
} from "./helpers/account-session.ts";

test("administrer les comptes : accès réservé", async ({ app, browser, screen }) => {
  const admin = adminCredentials();

  if (admin !== undefined) {
    await app.open("/login");
    await screen.getByLabel("Adresse électronique").fill(admin.email);
    await screen.getByLabel("Mot de passe").fill(admin.password);
    await screen.getByRole("main").getByRole("button", "Se connecter").tap();
    await expect(browser).toHaveURL(/\/$/);

    await app.open("/admin/users");
    await expect(screen.getByRole("heading", "Comptes")).toBeVisible();
    await expect(screen.getByText("Compte actuel").first()).toBeVisible();

    return;
  }

  const email = makeTestEmail("member");
  const password = makeTestPassword();

  await app.open("/signup");
  await screen.getByLabel("Adresse électronique").fill(email);
  await screen.getByLabel("Nom affiché").fill("Membre E2E");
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

  await app.open("/admin/users");
  await expect(screen.getByText("Cette page est réservée aux administrateurs.")).toBeVisible();
});
