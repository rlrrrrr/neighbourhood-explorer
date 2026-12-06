import { readFileSync, readdirSync } from "node:fs";
import { join } from "node:path";

export function makeTestEmail(label: string): string {
  return `e2e-${label}-${Date.now()}-${Math.random().toString(36).slice(2, 8)}@example.test`;
}

export function makeTestPassword(): string {
  return `E2e!${crypto.randomUUID()}`;
}

export function readConfirmationLink(email: string): string {
  const outboxDirectory = join(process.cwd(), "..", "data", "outbox");
  const files = readdirSync(outboxDirectory).filter((file) => file.endsWith(".txt"));

  for (const file of files.reverse()) {
    const content = readFileSync(join(outboxDirectory, file), "utf8");

    if (!content.includes(`To: ${email}`)) {
      continue;
    }

    const link = content.match(/https?:\/\/[^\s]*\/confirm-email\?userId=[^\s]+/);

    if (link === null) {
      throw new Error(`Lien de confirmation introuvable pour ${email}`);
    }

    return link[0];
  }

  throw new Error(`Courrier de confirmation introuvable pour ${email}`);
}

export function adminCredentials(): { email: string; password: string } | undefined {
  const email = process.env.E2E_ADMIN_EMAIL;
  const password = process.env.E2E_ADMIN_PASSWORD;

  if (
    email === undefined ||
    password === undefined ||
    email.length === 0 ||
    password.length === 0
  ) {
    return undefined;
  }

  return { email, password };
}
