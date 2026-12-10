import { z } from "zod";
import { name, note, ruleSchema } from "@/domain/model";
export const eventSchema = z.object({
  externalUserId: name,
  fullName: name.nullish().describe("Customer name to save when the account is created or its name is missing."),
  eventKey: name.describe("Key of the published point rule in your loyalty system."),
  customerAmount: z.number().min(0).optional().describe("Purchase total in your currency's main unit. Used by Percentage and Ratio rules."),
  eventValue: z.number().min(0).optional().meta({ deprecated: true, description: "Legacy alias for customerAmount." }),
  referenceId: z.string().max(100).nullish(), description: note.nullish(),
  mobile: z.string().max(40).nullish(), email: z.string().max(254).nullish(), metadata: z.unknown().optional(),
}).refine(
  ({ customerAmount, eventValue }) => customerAmount === undefined || eventValue === undefined || customerAmount === eventValue,
  { path: ["customerAmount"], message: "customerAmount and eventValue must match when both are provided." },
);

export const ruleInput = ruleSchema.pick({ eventKey: true, calculationType: true, value: true });
