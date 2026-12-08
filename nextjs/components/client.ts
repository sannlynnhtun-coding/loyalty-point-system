import type { State } from "@/lib/model";
import type { Actor } from "@/lib/auth";

export type { Actor };
export type SystemView = Omit<State["systems"][number], "apiKey"> & { apiKey: string | null };
export type LedgerView = State["ledger"][number] & { externalUserId: string };
export type ClaimView = State["claims"][number] & { externalUserId: string; rewardName: string };
export type RuleView = State["rules"][number];
export type Account = State["accounts"][number];
export type Reward = State["rewards"][number];
export type Page<T> = { items: T[]; totalCount: number; totalPages: number; page: number };
export type Stats = { userCount: number; pendingRedemptions: number; lowStockRewards: number };
export type Insights = { issuedPoints: number; redeemedPoints: number; dailyPointMovement: { date: string; issuedPoints: number; redeemedPoints: number }[] };

export class RequestError extends Error {
  constructor(public status: number, message: string) { super(message); }
}

export async function api<T>(path: string, options?: { method?: string; body?: unknown; system?: string; signal?: AbortSignal }): Promise<T> {
  const headers: Record<string, string> = { "x-loyalty-browser": "1" };
  if (options?.system) headers["x-system-id"] = options.system;
  if (options?.body !== undefined) headers["Content-Type"] = "application/json";
  const response = await fetch("/api/v1/" + path, {
    method: options?.method, headers, signal: options?.signal, cache: "no-store",
    body: options?.body === undefined ? undefined : JSON.stringify(options.body),
  });
  const text = await response.text();
  let payload;
  try { payload = text ? JSON.parse(text) : undefined; } catch { payload = undefined; }
  if (!response.ok) throw new RequestError(response.status, payload?.error || text || "The request could not be completed.");
  return payload as T;
}

export function message(error: unknown) {
  return error instanceof Error ? error.message : "The request could not be completed.";
}

const number = Intl.NumberFormat("en");
export const formatNumber = (count: number) => number.format(count);
export const formatDate = (value: string) => Intl.DateTimeFormat("en", { month: "short", day: "numeric", timeZone: "UTC" }).format(new Date(value));
