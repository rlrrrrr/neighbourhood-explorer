import { test } from "@e2e-dev/web";
import { expect } from "e2e";

test("lire les avis puis les tendances", async ({ app, browser, screen }) => {
  await app.open("/data");
  await screen.getByLabel("Rechercher un quartier").fill("Fatih");

  const row = screen.getByRole("row").filter({ hasText: "Fatih Mahallesi" }).first();
  await expect(row).toBeVisible();
  await row.getByRole("button", "Voir les avis").tap();

  const panel = screen.getByRole("complementary", "Avis du quartier");
  await expect(panel).toBeVisible();
  await expect(panel.getByRole("heading", "Avis du quartier")).toBeVisible();
  await screen.getByRole("button", "Fermer les avis").tap();
  await expect(screen.getByRole("button", "Fermer les avis")).toBeHidden();

  await screen.getByRole("button", "Tendances").tap();
  await expect(browser).toHaveURL(/\/trending$/);
  await expect(screen.getByRole("heading", "Quartiers tendances")).toBeVisible();

  const trendingRow = screen.getByRole("listitem").filter({ hasText: "Fatih Mahallesi" }).first();
  await expect(trendingRow).toBeVisible();
  await expect(trendingRow.getByText(/Score :/)).toBeVisible();
  await trendingRow.getByRole("button", "Voir sur la carte").tap();
  await expect(browser).toHaveURL(/\/map\?/);
  expect(await browser.url()).toMatch(/neighborhood=\d+/);
});
