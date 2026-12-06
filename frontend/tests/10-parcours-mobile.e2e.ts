import { test } from "@e2e-dev/web";
import { expect } from "e2e";

test("parcours mobile : navigation, pas de débordement, sélection, favori", async ({
  app,
  browser,
  screen,
}) => {
  await browser.setViewport({ width: 390, height: 844 });
  await app.open("/");

  await expect(screen.getByRole("button", "Chat").first()).toBeVisible();
  await expect(screen.getByRole("button", "Carte").first()).toBeVisible();
  await expect(screen.getByRole("button", "Données").first()).toBeVisible();
  await expect(screen.getByRole("button", "Tendances").first()).toBeVisible();

  const noOverflow = await browser.evaluate(
    () => document.documentElement.scrollWidth <= window.innerWidth + 1,
  );

  expect(noOverflow).toBe(true);

  await screen.getByRole("button", "Carte").first().tap();
  await expect(browser).toHaveURL(/\/map$/);
  await expect(screen.getByRole("region", "Carte des quartiers")).toBeVisible();

  await expect(screen.getByLabel("Aller à un quartier")).toBeVisible();
  await screen
    .getByLabel("Aller à un quartier")
    .selectOption({ label: "Fatih Mahallesi · Çatalca" });
  await expect(browser).toHaveURL(/neighborhood=\d+/);

  await screen.getByRole("button", "Enregistrer").tap();
  const savedNeighborhoodId = new URL(await browser.url()).searchParams.get("neighborhood") ?? "";
  expect(savedNeighborhoodId).not.toBe("");
  const savedIds = await browser.evaluate(() => window.localStorage.getItem("favorites:local:v1"));
  expect(savedIds ?? "").toContain(savedNeighborhoodId);
  await browser.reload();
  await expect(screen.getByRole("button", "Enregistré", { pressed: true })).toBeVisible();
});
