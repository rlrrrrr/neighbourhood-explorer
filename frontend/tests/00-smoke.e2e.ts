import { test } from "@e2e-dev/web";
import { expect } from "e2e";
import { makeTestEmail } from "./helpers/account-session.ts";

test("smoke : l accueil s ouvre", async ({ app, browser, screen }) => {
  await app.open("/");
  await expect(browser).toHaveURL(/\/$/);
  await expect(screen.getByRole("button", "Explorer la carte")).toBeVisible();
  expect(makeTestEmail("smoke")).toContain("@example.test");
});
