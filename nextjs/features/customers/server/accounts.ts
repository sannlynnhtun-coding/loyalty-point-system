import { randomUUID } from "node:crypto";
import { z } from "zod";
import { requireCondition } from "@/domain/errors";
import { type State, type Account } from "@/domain/model";
import { postLedger } from "@/domain/points/ledger";
import { createAccountInput as accountInput, adjustmentInput } from "../schemas";
export function createAccount(state: State, systemId: string, input: z.infer<typeof accountInput>) {
  requireCondition(!findAccount(state, systemId, input.externalUserId), 409, "That customer already exists.");
  const account: Account = {
    id: randomUUID(), systemId, externalUserId: input.externalUserId, fullName: input.fullName ?? null,
    mobile: input.mobile ?? null, email: input.email ?? null, tier: "Bronze",
    currentBalance: 0, lifetimePoints: 0, updatedAt: new Date().toISOString(),
  };
  state.accounts.push(account);
  return account;
}

export function findAccount(state: State, systemId: string, externalUserId: string) {
  return state.accounts.find(account => account.systemId === systemId && account.externalUserId === externalUserId);
}

export function adjustPoints(state: State, account: Account, input: z.infer<typeof adjustmentInput>) {
  const add = input.direction === "Add";
  requireCondition(add || account.currentBalance >= input.points, 400, "Insufficient balance.");
  postLedger(state, account, { eventKey: add ? "MANUAL_ADD" : "MANUAL_DEDUCT",
    pointDelta: input.points * (add ? 1 : -1), referenceId: null, description: input.reason }, add);
  return account;
}

export function accountView(account: Account) {
  const { tier: _legacyTier, ...view } = account;
  return view;
}
