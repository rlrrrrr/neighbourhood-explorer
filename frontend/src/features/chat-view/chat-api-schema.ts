import * as z from "zod";
import type { components } from "../../generated/api";

export type ChatTurnResult = components["schemas"]["ChatTurnResult"];

export type ChatMatch = components["schemas"]["ChatMatch"];

export type ChatReference = components["schemas"]["ChatReference"];

export type ChatCoverage = components["schemas"]["ChatCoverage"];

export type ChatAction = components["schemas"]["ChatAction"];

export type ChatActionOption = components["schemas"]["ChatActionOption"];

export type ChatTurnAcceptedResponse = components["schemas"]["ChatTurnAcceptedResponse"];

export type AiJobResponse = components["schemas"]["AiJobResponse"];

export type AiJobError = components["schemas"]["AiJobError"];

const chatReasonSchema = z.object({
  metricKey: z.string(),
  effect: z.enum(["positive", "negative"]),
});

const chatMatchSchema = z.object({
  neighborhoodId: z.number(),
  name: z.string(),
  districtName: z.string(),
  matchPercent: z.number().int().min(0).max(100),
  isPartial: z.boolean(),
  reasons: z.array(chatReasonSchema),
  limits: z.array(chatReasonSchema),
});

const chatReferenceSchema = z.object({
  neighborhoodId: z.number(),
  name: z.string(),
  districtName: z.string(),
  profile: z.literal("own"),
});

const chatClarificationSchema = z.object({
  metricKey: z.string(),
});

const chatCoverageSchema = z.object({
  approximated: z.array(z.string()),
  uncertain: z.array(chatClarificationSchema),
  conflicts: z.array(z.string()),
  notCovered: z.array(z.string()),
});

const chatActionOptionSchema = z.object({
  id: z.number(),
  name: z.string(),
  districtName: z.string().nullish(),
  level: z.enum(["district", "neighborhood"]),
});

const chatActionSchema = z.object({
  type: z.enum(["ask", "open", "notice"]),
  code: z.string(),
  options: z.array(chatActionOptionSchema),
  metricKeys: z.array(z.string()),
});

export const chatTurnResultSchema = z.object({
  matches: z.array(chatMatchSchema),
  reference: chatReferenceSchema.nullish(),
  coverage: chatCoverageSchema,
  actions: z.array(chatActionSchema),
  methodVersion: z.string(),
}) satisfies z.ZodType<ChatTurnResult>;

export const chatTurnAcceptedSchema = z.object({
  jobId: z.string().min(1),
  status: z.literal("queued"),
}) satisfies z.ZodType<ChatTurnAcceptedResponse>;

const aiJobErrorSchema = z.object({
  code: z.string(),
  detail: z.string(),
});

export const aiJobResponseSchema = z.object({
  jobId: z.string().min(1),
  status: z.enum(["queued", "running", "succeeded", "failed", "cancelled"]),
  stage: z.enum(["queued", "gates", "concepts", "directions", "adjustments", "scoring"]).nullish(),
  result: chatTurnResultSchema.nullish(),
  error: aiJobErrorSchema.nullish(),
}) satisfies z.ZodType<AiJobResponse>;
