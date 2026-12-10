

import { type System } from "@/domain/model";
import type { Actor } from "@/shared/types/actor";

export const systemView = (system: System, actor: Actor) => ({
  ...system, apiKey: actor.permissions.includes("systems.ViewCredentials") ? system.apiKey : null,
});
