import type { State } from "@/domain/model";
export type Account = Omit<State["accounts"][number], "tier">;
