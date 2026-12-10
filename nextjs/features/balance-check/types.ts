export type Reconcile = { mismatchCount: number; mismatches: { accountId: string; externalUserId: string; currentBalance: number; expectedBalance: number }[] };
