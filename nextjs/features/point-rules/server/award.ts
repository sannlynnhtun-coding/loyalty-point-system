import { z } from "zod";
import { requireCondition } from "@/domain/errors";
import type { State } from "@/domain/model";
import { calculatePoints } from "@/domain/points/calculation";
import { postLedger } from "@/domain/points/ledger";
import { createAccount, findAccount } from "@/features/customers/server/accounts";
import { eventSchema } from "../schemas";
export function processEvent(state: State, systemId: string, input: z.infer<typeof eventSchema>) {
  let account = findAccount(state, systemId, input.externalUserId);
  const referenceId = input.referenceId || null;
  if (account && referenceId && state.ledger.some(row => row.accountId === account?.id &&
      row.eventKey === input.eventKey && row.referenceId === referenceId)) {
    return { value: { currentBalance: account.currentBalance }, changed: false };
  }

  const rule = state.rules.find(row => row.systemId === systemId && row.eventKey === input.eventKey && row.status === "Published");
  requireCondition(rule, 400, `No active rule found for event ${input.eventKey} in system ${systemId}`);
  const amount = calculatePoints(rule.calculationType, rule.value, input.customerAmount ?? input.eventValue ?? 0);
  if (!amount) return { value: { currentBalance: account?.currentBalance ?? 0 }, changed: false };
  account ??= createAccount(state, systemId, input);
  postLedger(state, account, {
    eventKey: input.eventKey, pointDelta: amount, referenceId, metadata: input.metadata,
    description: input.description || `Awarded ${amount} points for ${input.eventKey}`,
  }, true);
  account.fullName ??= input.fullName ?? null;
  return { value: { currentBalance: account.currentBalance }, changed: true };
}
