import { JWT } from "google-auth-library";
import { randomUUID } from "node:crypto";
import { readFile, rename, writeFile } from "node:fs/promises";
import { resolve } from "node:path";
import { ApiError } from "@/domain/errors";
import { collections, emptyState, stateSchema, type State } from "@/domain/model";

const title = "Loyalty Store";
const sheetId = 61025;
const gridRows = 20_000;
const rowLimit = 1_800_000;
const revisionId = (revision: number) => `loyalty_revision_${revision}`;
type Snapshot = { version: number; state: State; rows: number };
type Rows = (number | string)[][];

export type Store = {
  read(): Promise<Snapshot>;
  compareAndSet(snapshot: Snapshot, state: State): Promise<boolean>;
};

function encode(version: number, state: State): Rows {
  const rows: Rows = [[version, "Loyalty Store v1"], ["Collection", "Record", "Data"]];
  for (const collection of collections) {
    for (const record of state[collection]) {
      const data = JSON.stringify(record);
      if (data.length > 45_000) throw new ApiError(413, "A spreadsheet record exceeds the supported size.");
      rows.push([collection, "id" in record ? record.id : "systemId" in record ? record.systemId : record.name, data]);
    }
  }
  if (rows.length > gridRows || Buffer.byteLength(JSON.stringify(rows)) > rowLimit)
    throw new ApiError(503, "The loyalty spreadsheet has reached its supported capacity.");
  return rows;
}

function decode(rows: Rows): Snapshot {
  const version = rows[0]?.[0];
  if (typeof version !== "number" || !Number.isSafeInteger(version) || version < 0 || rows[0]?.[1] !== "Loyalty Store v1")
    throw new ApiError(503, "The loyalty spreadsheet has not been initialized or its revision is invalid.");
  const data: Record<string, unknown[]> = emptyState();
  try {
    for (const [collection, , record] of rows.slice(2)) {
      if (!collections.includes(collection as keyof State) || typeof record !== "string") throw new Error();
      data[collection].push(JSON.parse(record));
    }
    return { version, state: stateSchema.parse(data), rows: rows.length };
  } catch {
    throw new ApiError(503, "The loyalty spreadsheet contains an invalid record.");
  }
}

const revisionRange = { sheetId, startRowIndex: 0, endRowIndex: 1, startColumnIndex: 0, endColumnIndex: 1 };

function revisionRequest(version: number) {
  return { addNamedRange: { namedRange: {
    namedRangeId: revisionId(version), name: revisionId(version), range: revisionRange,
  } } };
}

function cells(rows: Rows, endRowIndex: number) {
  return { updateCells: {
    range: { sheetId, startRowIndex: 0, endRowIndex, startColumnIndex: 0, endColumnIndex: 3 },
    rows: rows.map(row => ({ values: row.map(value => ({ userEnteredValue:
      typeof value === "number" ? { numberValue: value } : { stringValue: value } })) })),
    fields: "userEnteredValue",
  } };
}

class SheetsStore implements Store {
  private readonly url: string;
  private readonly client: JWT;

  constructor() {
    const { GOOGLE_SHEETS_ID: id, GOOGLE_SERVICE_ACCOUNT_EMAIL: email, GOOGLE_PRIVATE_KEY: privateKey } = process.env;
    if (!id || !/^[\w-]+$/.test(id) || !email || !privateKey)
      throw new ApiError(503, "Configure Google Sheets credentials before using loyalty storage.");
    this.url = `https://sheets.googleapis.com/v4/spreadsheets/${id}`;
    this.client = new JWT({
      email, key: privateKey.replace(/\\n/g, "\n"),
      scopes: ["https://www.googleapis.com/auth/spreadsheets"],
    });
  }

  private async request<T>(path: string, requests?: unknown[]): Promise<{ status: number; data: T }> {
    try {
      return await this.client.request<T>({
        url: this.url + path, method: requests ? "POST" : "GET",
        data: requests && { requests }, retry: false, timeout: 8_000,
        validateStatus: () => true,
      });
    } catch {
      throw new ApiError(503, "Google Sheets is temporarily unavailable.");
    }
  }

  async read(): Promise<Snapshot> {
    const range = encodeURIComponent(`'${title}'!A:C`);
    const result = await this.request<{ values?: Rows }>(`/values/${range}?valueRenderOption=UNFORMATTED_VALUE`);
    if (result.status === 400) throw new ApiError(503, "Initialize the loyalty spreadsheet before using the app.");
    if (result.status !== 200) throw new ApiError(503, "Google Sheets could not be read. Check access and quotas.");
    return decode(result.data.values ?? []);
  }

  async compareAndSet(snapshot: Snapshot, state: State): Promise<boolean> {
    const next = snapshot.version + 1;
    const rows = encode(next, state);
    // A missing named range is an error for update, but deletion alone is a no-op.
    // Validate the previous ID before rotating the marker and writing the rows.
    const result = await this.request(":batchUpdate", [
      { updateNamedRange: { namedRange: { namedRangeId: revisionId(snapshot.version), range: revisionRange }, fields: "range" } },
      revisionRequest(next),
      { deleteNamedRange: { namedRangeId: revisionId(snapshot.version) } },
      cells(rows, Math.max(snapshot.rows, rows.length)),
    ]);
    if (result.status === 200) return true;
    if (result.status === 400 && (await this.read()).version !== snapshot.version) return false;
    throw new ApiError(503, "Google Sheets could not confirm the write. Retry integrations with the same reference ID.");
  }

  async initialize() {
    const result = await this.request<{ sheets?: { properties: { title: string } }[] }>("?fields=sheets.properties.title");
    if (result.status !== 200) throw new ApiError(503, "Google Sheets is inaccessible. Confirm the spreadsheet is shared with the service account.");
    if (result.data.sheets?.some(sheet => sheet.properties.title === title)) {
      await this.read();
      return false;
    }
    const rows = encode(0, emptyState());
    const creation = await this.request(":batchUpdate", [
      { addSheet: { properties: { sheetId, title, gridProperties: { rowCount: gridRows, columnCount: 3, frozenRowCount: 2 } } } },
      revisionRequest(0),
      cells(rows, rows.length),
    ]);
    if (creation.status !== 200) throw new ApiError(503, "Google Sheets could not initialize the loyalty tab. Check Editor access and try again.");
    return true;
  }
}

let sheets: SheetsStore | undefined;
export function initializeSheets() {
  return (sheets ??= new SheetsStore()).initialize();
}

let queue: Promise<unknown> = Promise.resolve();
const file = () => resolve("loyalty-demo.json");

const demoStore: Store = {
  async read() {
    try {
      return decode(JSON.parse(await readFile(file(), "utf8")));
    } catch (error) {
      if ((error as NodeJS.ErrnoException).code === "ENOENT") return decode(encode(0, emptyState()));
      throw error;
    }
  },
  compareAndSet(snapshot, state) {
    const operation = queue.then(async () => {
      if ((await demoStore.read()).version !== snapshot.version) return false;
      const temp = file() + "." + randomUUID();
      await writeFile(temp, JSON.stringify(encode(snapshot.version + 1, state)), { mode: 0o600 });
      await rename(temp, file());
      return true;
    });
    queue = operation.catch(() => undefined);
    return operation;
  },
};

export const isDemo = () => process.env.LOYALTY_DEMO === "1" && !process.env.VERCEL;
export function storage(): Store {
  return isDemo() ? demoStore : (sheets ??= new SheetsStore());
}

export async function transact<T>(
  store: Store, operation: (state: State) => { value: T; changed: boolean },
): Promise<T> {
  for (let attempt = 0; attempt < 4; attempt++) {
    const snapshot = await store.read();
    const { value, changed } = operation(snapshot.state);
    if (!changed || await store.compareAndSet(snapshot, snapshot.state)) return value;
    await new Promise(resolve => setTimeout(resolve, 20 * 2 ** attempt + Math.random() * 20));
  }
  throw new ApiError(503, "The loyalty store is busy. Retry using the same reference ID.");
}
