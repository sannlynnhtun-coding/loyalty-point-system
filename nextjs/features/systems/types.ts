import type { State } from "@/domain/model";
export type SystemView = Omit<State["systems"][number], "apiKey"> & { apiKey: string | null };
