

import { type Claim, type State } from "@/domain/model";


export function claimView(state: State, claim: Claim) {
  return { ...claim, redeemedAt: claim.createdAt,
    externalUserId: state.accounts.find(row => row.id === claim.accountId)?.externalUserId ?? "",
    rewardName: state.rewards.find(row => row.id === claim.rewardId)?.name ?? "" };
}
