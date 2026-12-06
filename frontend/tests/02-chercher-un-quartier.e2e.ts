import { test } from "@e2e-dev/web";
import { expect } from "e2e";

test("chercher un quartier en langage naturel", async ({ app, browser, request, screen }) => {
  const health = await request.get("/api/v1/health");
  expect(health).toBeOK();
  const healthBody = await health.json<{ ai: string }>();

  await app.open("/chat");
  await screen
    .getByLabel("Décris le quartier que tu cherches")
    .fill("Un quartier calme avec des cafés, près du métro");
  await screen.getByRole("button", "Envoyer").tap();

  const aiReady = healthBody.ai === "ready" || healthBody.ai === "warming";

  if (!aiReady) {
    const alert = screen.getByRole("alert").first();
    await expect(alert).toBeVisible();
    await expect(alert).toContainText(/chat est désactivé|indisponible|Trop de demandes/i);
    await expect(screen.getByRole("button", "Réessayer").first()).toBeVisible();
    await screen.getByRole("button", "Carte").tap();
    await expect(browser).toHaveURL(/\/map$/);
    await expect(screen.getByRole("region", "Carte des quartiers")).toBeVisible();
  } else {
    const firstMatch = screen.getByRole("button", "Voir sur la carte").first();
    await expect(firstMatch).toBeVisible({ timeout: 120_000 });
    await firstMatch.tap();
    await expect(browser).toHaveURL(/\/map\?/);
    await expect(browser).toHaveURL(/neighborhood=\d+/);
  }
});
