import * as z from "zod";
import type { components } from "../../generated/api";

export type ChatTurnResult = components["schemas"]["ChatTurnResult"];

export type ChatMatch = components["schemas"]["ChatMatch"];

export type ChatReference = components["schemas"]["ChatReference"];

export type ChatCoverage = components["schemas"]["ChatCoverage"];

export type ChatAction = components["schemas"]["ChatAction"];

export type ChatActionOption = components["schemas"]["ChatActionOption"];

export type ChatTurnAcceptedResponse = components["schemas"]["ChatTurnAcceptedResponse"];

export type ChatTurnRequest = components["schemas"]["ChatTurnRequest"];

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
  neighborhoodId: z.number().nullish(),
  name: z.string(),
  districtName: z.string().nullish(),
  level: z.enum(["neighborhood", "district"]),
  profile: z.enum(["own", "district_weighted_mean"]),
});

const chatClarificationSchema = z.object({
  metricKey: z.string(),
});

const chatNotCoveredSchema = z.object({
  topic: z.string(),
});

const chatCoverageSchema = z.object({
  approximated: z.array(z.string()),
  uncertain: z.array(chatClarificationSchema),
  conflicts: z.array(z.string()),
  notCovered: z.array(chatNotCoveredSchema),
});

const chatActionOptionSchema = z.object({
  id: z.number(),
  name: z.string(),
  districtName: z.string().nullish(),
  level: z.enum(["district", "neighborhood"]),
});

const knownChatActionSchema = z.object({
  type: z.enum(["ask", "showMatches", "openCard", "fitBounds"]),
  code: z.string(),
  options: z.array(chatActionOptionSchema),
  metricKeys: z.array(z.string()),
});

const chatActionsSchema = z.array(z.unknown()).transform((actions) =>
  actions.flatMap((action) => {
    const parsed = knownChatActionSchema.safeParse(action);

    return parsed.success ? [parsed.data] : [];
  }),
);

export const chatTurnResultSchema = z.object({
  message: z.string(),
  matches: z.array(chatMatchSchema),
  reference: chatReferenceSchema.nullish(),
  coverage: chatCoverageSchema,
  actions: chatActionsSchema,
  methodVersion: z.string(),
}) satisfies z.ZodType<ChatTurnResult>;

export const chatTurnAcceptedSchema = z.object({
  jobId: z.string().min(1),
  status: z.enum(["queued", "running"]),
  queuePosition: z.number().int().min(0),
}) satisfies z.ZodType<ChatTurnAcceptedResponse>;

const aiJobErrorSchema = z.object({
  code: z.string(),
  detail: z.string(),
});

export const aiJobResponseSchema = z.object({
  jobId: z.string().min(1),
  status: z.enum(["queued", "running", "done", "failed", "cancelled"]),
  stage: z.enum(["gates", "understanding", "wish", "matching"]).nullish(),
  queuePosition: z.number().int().min(0),
  result: chatTurnResultSchema.nullish(),
  error: aiJobErrorSchema.nullish(),
}) satisfies z.ZodType<AiJobResponse>;
