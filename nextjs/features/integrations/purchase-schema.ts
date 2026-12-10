import { z } from "zod";
import { eventSchema } from "@/features/point-rules/schemas";
export const purchaseInput = eventSchema.safeExtend({
  referenceId: z.string().max(100).refine(value => value.trim().length > 0, "Enter an order reference."),
}).refine(input => input.customerAmount !== undefined || input.eventValue !== undefined, {
  path: ["customerAmount"], message: "Enter the purchase amount.",
});
