
export type * from "./types";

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
