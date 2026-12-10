import type { State } from "@/domain/model";
export type { Actor } from "@/shared/types/actor";
export type SystemView = Omit<State["systems"][number], "apiKey"> & { apiKey: string | null };

export type LedgerView = State["ledger"][number] & { externalUserId: string };

export type ClaimView = State["claims"][number] & { externalUserId: string; rewardName: string };

export type RuleView = State["rules"][number];

export type Account = State["accounts"][number];

export type Reward = State["rewards"][number];

export type Page<T> = { items: T[]; totalCount: number; totalPages: number; page: number };

export type Stats = { userCount: number; pendingRedemptions: number; lowStockRewards: number };

export type Insights = { issuedPoints: number; redeemedPoints: number; dailyPointMovement: { date: string; issuedPoints: number; redeemedPoints: number }[] };
