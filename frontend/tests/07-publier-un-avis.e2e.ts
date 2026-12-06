import { test } from "@e2e-dev/web";
import { expect } from "e2e";
import {
  makeTestEmail,
  makeTestPassword,
  readConfirmationLink,
} from "./helpers/account-session.ts";

test("publier, modifier et supprimer son propre avis", async ({ app, browser, screen }) => {
  const email = makeTestEmail("review");
  const password = makeTestPassword();

  await app.open("/signup");
  await screen.getByLabel("Adresse électronique").fill(email);
  await screen.getByLabel("Nom affiché").fill("Auteur E2E");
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

  await app.open("/map");
  await screen
    .getByLabel("Aller à un quartier")
    .selectOption({ label: "Fatih Mahallesi · Çatalca" });
  await screen.getByRole("button", "Avis").tap();
  const panel = screen.getByRole("complementary", "Avis");
  await expect(panel).toBeVisible();

  const uniqueBody = `Avis E2E ${Date.now()}`;
  await panel.getByRole("radio", "4 / 5").tap();
  await panel.getByPlaceholder(/Partage ton expérience/).fill(uniqueBody);
  await panel.getByRole("button", "Publier").tap();
  await expect(panel.getByText(uniqueBody)).toBeVisible();
  await expect(panel.getByText("Mon avis").first()).toBeVisible();

  const updatedBody = `${uniqueBody} modifié`;
  await expect(panel.getByText("Modifier ton avis")).toBeVisible();
  await panel.getByPlaceholder(/Partage ton expérience/).fill(updatedBody);
  await panel.getByRole("button", "Mettre à jour").tap();
  await expect(panel.getByText(updatedBody).first()).toBeVisible();

  await panel.getByRole("button", "Supprimer cet avis").tap();
  await expect(panel.getByRole("button", "Supprimer cet avis")).toHaveCount(0);
});
