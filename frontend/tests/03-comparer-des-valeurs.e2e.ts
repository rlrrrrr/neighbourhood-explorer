import { test } from "@e2e-dev/web";
import { expect } from "e2e";

test("comparer des valeurs : tri, recherche, voir sur la carte, pagination", async ({
  app,
  browser,
  screen,
}) => {
  await app.open("/data");
  await expect(screen.getByRole("button", "Données")).toBeVisible();

  await screen.getByLabel("Trier par").selectOption({ label: "Densité de cafés" });
  await expect(browser).toHaveURL(/sort=cafes_density/);
  await expect(browser).toHaveURL(/order=desc/);

  await screen.getByLabel("Rechercher un quartier").fill("Burgazada");
  const row = screen.getByRole("row").filter({ hasText: "Burgazada Mahallesi" }).first();
  await expect(row).toBeVisible();
  expect(await browser.url()).not.toMatch(/Burgazada/);

  await row.getByRole("button", "Voir sur la carte").tap();
  await expect(browser).toHaveURL(/\/map\?/);
  await expect(browser).toHaveURL(/neighborhood=\d+/);

  await app.open("/data");
  await screen.getByRole("button", "Suivant").tap();
  await expect(screen.getByText(/\b51\b/).first()).toBeVisible();
  await screen.getByRole("button", "Précédent").tap();
  await expect(screen.getByText(/\b1\b/).first()).toBeVisible();
});
