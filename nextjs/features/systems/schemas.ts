import { z } from "zod";
import { systemId as systemIdSchema, name } from "@/domain/model";
export const systemInput = z.object({ systemId: systemIdSchema, displayName: name });
