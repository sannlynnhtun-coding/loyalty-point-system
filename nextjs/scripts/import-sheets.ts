import { loadEnvConfig } from "@next/env";
import { readFile } from "node:fs/promises";
import { collections, stateSchema, type State } from "@/domain/model";
import { isDemo, storage, transact } from "@/server/storage/store";

loadEnvConfig(process.cwd());

function validate(state: State) {
  const unique = (collection: string, keys: string[]) => {
    if (new Set(keys).size !== keys.length) throw new Error(`The export has duplicate records in ${collection}.`);
  };
  const systems = new Set(state.systems.map(row => row.systemId));
  const accounts = new Map(state.accounts.map(row => [row.id, row]));
  const rewards = new Map(state.rewards.map(row => [row.id, row]));
  unique("systems", [...state.systems.map(row => row.systemId)]);
  unique("accounts", state.accounts.map(row => row.id));
  unique("customer IDs", state.accounts.map(row => JSON.stringify([row.systemId, row.externalUserId])));
  unique("rewards", state.rewards.map(row => row.id));
  unique("rules", state.rules.map(row => String(row.id)));
  unique("published rules", state.rules.filter(row => row.status === "Published").map(row => JSON.stringify([row.systemId, row.eventKey])));
  unique("ledger", state.ledger.map(row => row.id));
  unique("claims", state.claims.map(row => row.id));
  unique("stock", state.stock.map(row => row.id));
  unique("member usernames", state.members.map(row => row.username.toLowerCase()));
  unique("roles", state.roles.map(row => row.name.toLowerCase()));

  for (const collection of [state.accounts, state.rewards, state.rules, state.ledger, state.claims, state.stock]) {
    if (collection.some(row => !systems.has(row.systemId))) throw new Error("The export references a missing system.");
  }
  if (state.ledger.some(row => accounts.get(row.accountId)?.systemId !== row.systemId) ||
      state.claims.some(row => accounts.get(row.accountId)?.systemId !== row.systemId ||
        rewards.get(row.rewardId)?.systemId !== row.systemId) ||
      state.stock.some(row => rewards.get(row.rewardId)?.systemId !== row.systemId)) {
    throw new Error("The export has missing or cross-system customer or reward references.");
  }
}

async function main() {
  const [path, mode] = process.argv.slice(2);
  if (!path || (mode && mode !== "--apply")) throw new Error("Usage: npm run sheets:import -- <private-export-path> [--apply]");
  const parsed = stateSchema.safeParse(JSON.parse(await readFile(path, "utf8")));
  if (!parsed.success) {
    const issue = parsed.error.issues[0];
    throw new Error("The export does not match the Sheets schema at " + issue.path.join(".") + ".");
  }
  validate(parsed.data);
  const summary = collections.map(name => name + "=" + parsed.data[name].length).join(" ");
  if (!mode) { console.log("Verified export counts. " + summary); return; }
  if (isDemo()) throw new Error("Disable demo mode before importing into Google Sheets.");
  await transact(storage(), current => {
    if (collections.some(name => current[name].length)) throw new Error("Import requires an empty loyalty spreadsheet.");
    Object.assign(current, parsed.data);
    return { value: undefined, changed: true };
  });
  console.log("Imported export counts. " + summary);
}

main().catch((error: Error) => {
  console.error(error instanceof SyntaxError ? "The export is not valid JSON." : error.message);
  process.exitCode = 1;
});
