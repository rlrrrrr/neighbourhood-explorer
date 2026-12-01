import { describe, expect, it } from "vite-plus/test";
import { favoritesResponseSchema } from "./account-schemas";

describe("favorites response schema", () => {
  it("accepts the timestamps serialized by the accounts API", () => {
    const result = favoritesResponseSchema.safeParse({
      items: [
        {
          targetType: "neighborhood",
          targetId: "40512",
          name: "Caferağa",
          district: "Kadıköy",
          createdAt: "2026-11-27T10:00:00.1234567+00:00",
        },
      ],
    });

    expect(result.success).toBe(true);
  });

  it("accepts a saved area whose name cannot be resolved anymore", () => {
    const result = favoritesResponseSchema.safeParse({
      items: [
        {
          targetType: "neighborhood",
          targetId: "12345",
          name: null,
          district: null,
          createdAt: "2026-11-27T10:00:00Z",
        },
      ],
    });

    expect(result.success).toBe(true);
  });
});
