import { z } from "zod";
import { rewardSchema, points, note } from "@/domain/model";
export const rewardInput = rewardSchema.pick({ name: true, pointCost: true, stockQuantity: true, isActive: true, description: true })
  .extend({ stockQuantity: points.nullish(), isActive: z.boolean().optional(), description: note.nullish() });
