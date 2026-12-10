

import { type State } from "@/domain/model";

import { byRecent } from "@/shared/utils/query";

export function history(state: State, accountId: string) {
  return state.ledger.filter(row => row.accountId === accountId).sort(byRecent).map(row => {
    const claim = state.claims.find(claim => claim.id === row.referenceId && claim.accountId === row.accountId);
    return { ...row, externalUserId: state.accounts.find(account => account.id === accountId)?.externalUserId ?? "",
      rewardId: claim?.rewardId ?? null, redemptionStatus: claim?.status ?? null, redeemedAt: claim?.createdAt ?? null,
      rewardName: claim ? state.rewards.find(reward => reward.id === claim.rewardId)?.name ?? null : null };
  });
}
