import { z } from "zod";
import { name } from "@/domain/model";
export const merchantRegistration = z.object({
  shopName: name,
  email: z.string().trim().toLowerCase().pipe(z.email().max(120)),
  password: z.string().min(14).max(256),
});
