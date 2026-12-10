import { z } from "zod";
import { name, note } from "@/domain/model";
export const claimInput = z.object({
  externalUserId: name, rewardId: z.guid(), notes: note.nullish(),
  referenceId: z.string().trim().min(1).max(100).nullish(),
});

export const claimStatusInput = z.object({
  status: z.enum(["Fulfilled", "Cancelled"]), staffNote: note.nullish(), cancelReason: note.nullish(),
});
