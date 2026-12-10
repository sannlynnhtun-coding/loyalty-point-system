
export type Stats = { userCount: number; pendingRedemptions: number; lowStockRewards: number };

export type Insights = { issuedPoints: number; redeemedPoints: number; dailyPointMovement: { date: string; issuedPoints: number; redeemedPoints: number }[] };
