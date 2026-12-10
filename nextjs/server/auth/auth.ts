import type { Actor } from "@/shared/types/actor";
export type { Actor } from "@/shared/types/actor";
import { createHmac, createHash, pbkdf2, randomBytes, scrypt, timingSafeEqual } from "node:crypto";
import { promisify } from "node:util";
import { z } from "zod";
import { ApiError, requireCondition } from "@/domain/errors";
import { type State } from "@/domain/model";
import { isDemo } from "@/server/storage/store";

const derive = promisify(scrypt) as (password: string, salt: Buffer, length: number) => Promise<Buffer>;
const bootstrapId = "00000000-0000-4000-8000-000000000001";
const lifetime = 8 * 3600;
const tokenSchema = z.object({ sub: z.string(), exp: z.number(), v: z.string() });
type Member = State["members"][number];

export const catalog = [
  "systems.GetSystems", "systems.GetSystemsPaged", "systems.ViewCredentials", "systems.CreateSystem", "systems.UpdateSystem", "systems.DeleteSystem",
  "accounts.GetAccounts", "accounts.GetAccountById", "accounts.GetAccountHistory", "accounts.CreateAccount", "accounts.UpdateAccount", "accounts.DeleteAccount",
  "rewards.GetRewards", "rewards.GetRewardById", "rewards.CreateReward", "rewards.UpdateReward", "rewards.DeleteReward",
  "admin.GetDashboardStats", "admin.GetDashboardInsights", "admin.GetDailyReport", "admin.QuickLookup",
  "admin.GetPendingRedemptions", "admin.GetRedemptionHistory", "admin.UpdateRedemptionStatus", "admin.SearchLedger", "admin.SearchLedgerPaged",
  "admin.GetRules", "admin.GetRulesPaged", "admin.CheckBalances", "admin.AdjustPoints", "admin.AdjustRewardStock",
  "admin.CreateRule", "admin.UpdateRule", "admin.PublishRule", "admin.DeleteRule", "admin.RepairBalances", "admin.RunReconciliation",
  "admin.RotateApiKey", "rbac.Manage",
];

const staff = catalog.filter(value => /\.(Get|Search|QuickLookup|UpdateRedemptionStatus|CheckBalances)/.test(value));
const manager = [...staff, ...catalog.filter(value =>
  /^(accounts|rewards)\.(Create|Update|Delete)|^admin\.(Adjust|CreateRule|UpdateRule|PublishRule|DeleteRule|RepairBalances|RunReconciliation)/.test(value))];
export const defaultRoles = [
  { name: "Staff", permissions: staff }, { name: "Manager", permissions: manager }, { name: "Admin", permissions: catalog },
];

export const merchantRole = "Merchant owner";
const merchantPermissions = [...new Set([...manager.filter(permission => !permission.startsWith("systems.")),
  "systems.GetSystems", "systems.GetSystemsPaged", "systems.ViewCredentials", "systems.UpdateSystem", "admin.RotateApiKey",
])];

function secret() {
  const value = isDemo() ? "loyalty-local-demo-only-signing-secret" : process.env.LOYALTY_SESSION_SECRET;
  requireCondition(value && Buffer.byteLength(value) >= 32, 503, "Configure the administrator session secret.");
  return value;
}

function bootstrap(): Member | undefined {
  const username = isDemo() ? "demo" : process.env.LOYALTY_ADMIN_USERNAME;
  const passwordHash = isDemo() ? "demo-only" : process.env.LOYALTY_ADMIN_PASSWORD_HASH;
  return username && passwordHash ? { id: bootstrapId, username, passwordHash, role: "Admin", active: true } : undefined;
}

export const constantEqual = (a: string, b: string) => {
  const left = Buffer.from(a);
  const right = Buffer.from(b);
  return left.length === right.length && timingSafeEqual(left, right);
};
const signature = (value: string) => createHmac("sha256", secret()).update(value).digest("base64url");
const version = (member: Member) => createHash("sha256").update(member.passwordHash).digest("base64url");
const cookieName = () => isDemo() ? "loyalty_demo_session" : "__Host-loyalty_session";

export const loginInput = z.object({ username: z.string().trim().min(1).max(120), password: z.string().min(1).max(256) });
export function isBootstrapUsername(username: string) {
  return bootstrap()?.username.toLowerCase() === username.toLowerCase();
}

export async function hashPassword(password: string) {
  const salt = randomBytes(16);
  const digest = Buffer.from(await derive(password, salt, 64));
  return salt.toString("hex") + ":" + digest.toString("hex");
}

const deriveLegacy = promisify(pbkdf2);
async function checkLegacyPassword(password: string, hash: string) {
  const encoded = Buffer.from(hash, "base64");
  if (encoded[0] === 0 && encoded.length === 49) {
    const actual = await deriveLegacy(password, encoded.subarray(1, 17), 1000, 32, "sha1");
    return timingSafeEqual(actual, encoded.subarray(17));
  }
  if (encoded[0] !== 1 || encoded.length < 45) return false;
  const algorithm = (["sha1", "sha256", "sha512"] as const)[encoded.readUInt32BE(1)];
  const iterations = encoded.readUInt32BE(5);
  const saltSize = encoded.readUInt32BE(9);
  const digest = encoded.subarray(13 + saltSize);
  if (!algorithm || iterations < 1 || iterations > 1_000_000 || saltSize < 16 ||
      saltSize > 128 || digest.length < 16 || digest.length > 128) return false;
  const actual = await deriveLegacy(password, encoded.subarray(13, 13 + saltSize), iterations, digest.length, algorithm);
  return timingSafeEqual(actual, digest);
}

async function checkPassword(password: string, passwordHash?: string, demoBootstrap = false) {
  if (demoBootstrap && isDemo()) return constantEqual(password, "loyalty-demo");
  if (passwordHash?.startsWith("aspnet:")) return checkLegacyPassword(password, passwordHash.slice(7));
  const [salt, digest] = (passwordHash ?? "").split(":");
  const valid = /^[a-f0-9]{32}$/i.test(salt ?? "") && /^[a-f0-9]{128}$/i.test(digest ?? "");
  const actual = Buffer.from(await derive(password, valid ? Buffer.from(salt, "hex") : Buffer.alloc(16), 64));
  return valid && timingSafeEqual(actual, Buffer.from(digest, "hex"));
}

export function actorFor(member: Member, state: State): Actor {
  if (member.systemId) {
    requireCondition(state.systems.some(system => system.systemId === member.systemId), 403, "The merchant shop is unavailable.");
    return { userId: member.id, username: member.username, role: merchantRole,
      permissions: merchantPermissions, systemId: member.systemId };
  }
  const role = [...state.roles, ...defaultRoles].find(row => row.name === member.role);
  return { userId: member.id, username: member.username, role: member.role,
    permissions: member.id === bootstrapId ? catalog : role?.permissions ?? [] };
}

export async function login(state: State, input: z.infer<typeof loginInput>) {
  const username = input.username.toLowerCase();
  const member = [bootstrap(), ...state.members].find(row => row?.username.toLowerCase() === username);
  const pending = member ? undefined : state.merchantApplications.find(row => row.email === username && row.status === "Pending");
  const valid = await checkPassword(input.password, member?.passwordHash ?? pending?.passwordHash ?? undefined, member?.id === bootstrapId);
  if (pending && valid) throw new ApiError(403, "Your merchant application is awaiting approval.");
  requireCondition(member?.active && valid, 401, "Invalid username or password.");
  const exp = Math.floor(Date.now() / 1000) + lifetime;
  const payload = Buffer.from(JSON.stringify({ sub: member.id, exp, v: version(member) })).toString("base64url");
  return { actor: actorFor(member, state), token: `${payload}.${signature(payload)}`, expiresAtUtc: new Date(exp * 1000).toISOString() };
}

export function tokenFrom(request: Request) {
  return request.headers.get("x-admin-token") || request.headers.get("authorization")?.match(/^Bearer (\S+)$/i)?.[1] ||
    request.headers.get("cookie")?.split(/;\s*/).find(part => part.startsWith(cookieName() + "="))?.split("=")[1];
}

export function verifyToken(request: Request) {
  const [payload, mac, extra] = (tokenFrom(request) ?? "").split(".");
  requireCondition(payload && mac && !extra && payload.length < 1_000 && constantEqual(mac, signature(payload)), 401, "Sign in to continue.");
  let token: z.infer<typeof tokenSchema>;
  try {
    token = tokenSchema.parse(JSON.parse(Buffer.from(payload, "base64url").toString()));
  } catch {
    throw new ApiError(401, "Sign in to continue.");
  }
  requireCondition(token.exp > Date.now() / 1000, 401, "Your session expired. Sign in to continue.");
  return token;
}

export function isBootstrapSession(token: ReturnType<typeof verifyToken>) {
  return token.sub === bootstrapId;
}

export function authorize(state: State, token: ReturnType<typeof verifyToken>, permission?: string) {
  const member = isBootstrapSession(token) ? bootstrap() : state.members.find(row => row.id === token.sub);
  requireCondition(member?.active && constantEqual(token.v, version(member)), 401, "Sign in to continue.");
  const actor = actorFor(member, state);
  requireCondition(!permission || actor.permissions.includes(permission), 403, "Your role does not grant access to this action.");
  return actor;
}

export function sessionCookie(token = "") {
  return `${cookieName()}=${token}; Path=/; HttpOnly; SameSite=Lax; Max-Age=${token ? lifetime : 0}${isDemo() ? "" : "; Secure"}`;
}

export function verifyOrigin(request: Request) {
  const origin = request.headers.get("origin");
  if (origin) {
    const host = request.headers.get("host") ?? new URL(request.url).host;
    const protocol = process.env.VERCEL ? "https:" : new URL(request.url).protocol;
    requireCondition(origin === `${protocol}//${host}`, 403, "Use the loyalty workspace to perform this action.");
  } else {
    requireCondition(request.headers.get("sec-fetch-site") !== "cross-site", 403, "Cross-site requests are forbidden.");
  }
}
