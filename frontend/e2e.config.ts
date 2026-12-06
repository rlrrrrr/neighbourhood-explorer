import type { E2EConfig } from "e2e";
import { web } from "@e2e-dev/web";

const app = {
  url: process.env.APP_URL ?? "http://127.0.0.1:5173",
  command: {
    executable: "vp",
    args: ["dev", "--host", "127.0.0.1", "--port", "5173"],
    reuseExisting: true,
    log: ".e2e/app.log",
  },
};

export default {
  projectId: "neighbourhood-explorer-web",
  targets: [
    {
      name: "chromium",
      engine: web({ viewport: { width: 1440, height: 900 }, locale: "fr", colorScheme: "light" }),
      app,
    },
  ],
  tests: "tests/**/*.e2e.ts",
  timeout: 180_000,
  assertionTimeout: 10_000,
  workers: 1,
  output: ".e2e/results",
} satisfies E2EConfig;
