import { test } from "@e2e-dev/web";
import { expect } from "e2e";

test("explorer la carte : lentille, sélection, fiche, recentrage", async ({
  app,
  browser,
  screen,
}) => {
  let metricValuesCalls = 0;
  await browser.route("**/metric-values**", async (route) => {
    metricValuesCalls += 1;
    await route.continue();
  });

  await app.open("/");
  await screen.getByRole("button", "Explorer la carte").tap();
  await expect(browser).toHaveURL(/\/map$/);
  await expect(screen.getByRole("region", "Carte des quartiers")).toBeVisible();

  await expect(screen.getByRole("button", "Quartiers", { pressed: true })).toBeVisible();
  await screen.getByRole("button", "La lentille").tap();
  await expect(screen.getByRole("button", "La lentille", { pressed: true })).toBeVisible();

  await expect(screen.getByRole("radio", "Densité de cafés")).toBeVisible();
  await expect.poll(() => metricValuesCalls).toBeGreaterThan(0);
  const before = metricValuesCalls;
  await screen.getByRole("radio", "Densité de cafés").tap();
  await expect(browser).toHaveURL(/sort=cafes_density/);
  await expect(screen.getByRole("radio", "Densité de cafés", { checked: true })).toBeVisible();
  expect(metricValuesCalls).toBe(before);

  await screen
    .getByLabel("Aller à un quartier")
    .selectOption({ label: "Fatih Mahallesi · Çatalca" });
  await expect(browser).toHaveURL(/neighborhood=\d+/);
  await expect(screen.getByRole("button", "Enregistrer")).toBeVisible();

  await screen.getByRole("button", "Recentrer sur la ville").tap();
  expect(await browser.url()).not.toMatch(/neighborhood=/);
});
