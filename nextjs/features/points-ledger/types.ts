import type { State } from "@/domain/model";
export type LedgerView = State["ledger"][number] & { externalUserId: string };
