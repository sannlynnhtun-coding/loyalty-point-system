import type { State } from "@/domain/model";
export type ClaimView = State["claims"][number] & { externalUserId: string; rewardName: string };
