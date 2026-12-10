import { z } from "zod";
import { name, note, points } from "@/domain/model";
const accountInput = z.object({
  externalUserId: name, fullName: name.nullish(), mobile: z.string().max(40).nullish(),
  email: z.string().max(254).nullish(), tier: name.optional(),
});

export const createAccountInput = accountInput;

export const updateAccountInput = accountInput.partial();

export const adjustmentInput = z.object({
  accountId: z.guid(), points: points.positive(), reason: note.min(1), direction: z.enum(["Add", "Deduct"]),
});
