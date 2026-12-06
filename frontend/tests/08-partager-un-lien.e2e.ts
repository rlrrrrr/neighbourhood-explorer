import { test } from "@e2e-dev/web";
import { expect } from "e2e";

test("partager un lien : restaurer la vue, recharger, retirer un critère", async ({
  app,
  browser,
  screen,
}) => {
  await app.open("/map");
  await screen
    .getByLabel("Aller à un quartier")
    .selectOption({ label: "Fatih Mahallesi · Çatalca" });
  await expect(browser).toHaveURL(/neighborhood=\d+/);
  const id = new URL(await browser.url()).searchParams.get("neighborhood") ?? "";
  expect(id).not.toBe("");

  await app.open(`/map?neighborhood=${id}&sort=cafes_density&order=desc`);
  await expect(screen.getByRole("region", "Carte des quartiers")).toBeVisible();
  expect(await screen.getByLabel("Aller à un quartier").inputValue()).toBe(id);
  await expect(browser).toHaveURL(/sort=cafes_density/);
  await expect(browser).toHaveURL(/order=desc/);

  await browser.reload();
  expect(await screen.getByLabel("Aller à un quartier").inputValue()).toBe(id);
  await expect(browser).toHaveURL(/sort=cafes_density/);

  await app.open(`/map?criteria=cafes_density&neighborhood=${id}`);
  await screen.getByRole("button", "La lentille").tap();
  await expect(screen.getByRole("button", "Retirer ce critère").first()).toBeVisible();
  await screen.getByRole("button", "Retirer ce critère").first().tap();
  expect(await browser.url()).not.toMatch(/criteria=/);
  expect(await browser.url()).toMatch(new RegExp(`neighborhood=${id}\\b`));
});
