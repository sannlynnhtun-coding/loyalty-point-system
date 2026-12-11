import { z } from "zod";

export const name = z.string().trim().min(1).max(120);
export const systemId = z.string().trim().regex(/^[a-zA-Z0-9][a-zA-Z0-9._-]{0,63}$/);
export const note = z.string().trim().max(1000);
export const points = z.number().int().min(0).max(2_147_483_647);
export const timestamp = z.string();
export const systemSchema = z.object({ systemId, displayName: name, apiKey: z.guid(), createdAt: timestamp, lastApiKeyRotatedAt: timestamp.nullable() });
export const accountSchema = z.object({
  id: z.guid(), systemId, externalUserId: name, fullName: name.nullable(),
  mobile: z.string().max(40).nullable(), email: z.string().max(254).nullable(),
  // Legacy persisted field only; customer APIs and screens do not expose membership tiers.
  currentBalance: points, lifetimePoints: points, tier: name, updatedAt: timestamp,
});
export const rewardSchema = z.object({
  id: z.guid(), systemId, name, description: note, pointCost: points.positive(),
  stockQuantity: points, isActive: z.boolean(),
});
export const ruleSchema = z.object({
  id: points.positive(), systemId, eventKey: name, calculationType: z.enum(["Ratio", "Flat", "Percentage"]),
  value: z.number().positive().max(2_147_483_647), status: z.enum(["Draft", "Published", "Archived"]),
  publishedAt: timestamp.nullable(),
});
export const ledgerSchema = z.object({
  id: z.union([z.guid(), z.string().regex(/^\d+$/)]), systemId, accountId: z.guid(), eventKey: name, pointDelta: z.number().int(),
  referenceId: z.string().nullable(), description: note, remainingPoints: points, createdAt: timestamp,
  expiryDate: timestamp.nullable(), metadata: z.unknown().optional(),
});
export const claimSchema = z.object({
  id: z.guid(), systemId, accountId: z.guid(), rewardId: z.guid(), pointCost: points,
  referenceId: z.string().nullable(), status: z.enum(["Pending", "Fulfilled", "Cancelled"]), notes: note.nullable(),
  staffNote: note.nullable(), cancelReason: note.nullable(), createdAt: timestamp,
  handledAt: timestamp.nullable(), handledBy: name.nullable(),
});
export const stockSchema = z.object({
  id: z.union([z.guid(), z.string().regex(/^\d+$/)]), systemId, rewardId: z.guid(), quantityDelta: z.number().int(),
  reason: note, createdAt: timestamp, handledBy: name,
});
export const memberSchema = z.object({
  id: z.guid(), username: name, passwordHash: z.string(), role: name, active: z.boolean(),
  systemId: systemId.optional(),
});
export const merchantStatus = z.enum(["Pending", "Approved", "Rejected"]);
export const merchantApplicationSchema = z.object({
  id: z.guid(), shopName: name, email: z.email().max(120), passwordHash: z.string().nullable(),
  status: merchantStatus, createdAt: timestamp, reviewedAt: timestamp.nullable(),
  reviewedBy: name.nullable(), systemId: systemId.nullable(),
});
export const roleSchema = z.object({ name, permissions: z.array(z.string()) });
const recordSchemas = {
  systems: systemSchema, accounts: accountSchema, rewards: rewardSchema, rules: ruleSchema,
  ledger: ledgerSchema, claims: claimSchema, stock: stockSchema, members: memberSchema, roles: roleSchema,
  merchantApplications: merchantApplicationSchema,
};
export const stateSchema = z.object({
  systems: z.array(systemSchema), accounts: z.array(accountSchema), rewards: z.array(rewardSchema),
  rules: z.array(ruleSchema), ledger: z.array(ledgerSchema), claims: z.array(claimSchema),
  stock: z.array(stockSchema), members: z.array(memberSchema), roles: z.array(roleSchema),
  merchantApplications: z.array(merchantApplicationSchema).default([]),
});
export type State = z.infer<typeof stateSchema>;
export type MerchantApplication = State["merchantApplications"][number];
export type System = State["systems"][number];
export type Account = State["accounts"][number];
export type Reward = State["rewards"][number];
export type Claim = State["claims"][number];
export type Rule = State["rules"][number];
export const collections = Object.keys(recordSchemas) as (keyof State)[];
export const emptyState = (): State => ({
  systems: [], accounts: [], rewards: [], rules: [], ledger: [], claims: [], stock: [], members: [], roles: [],
  merchantApplications: [],
});
