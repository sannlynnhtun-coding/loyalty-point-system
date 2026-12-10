import { Writable } from "node:stream";
import { createInterface } from "node:readline/promises";
import { hashPassword } from "@/server/auth/auth";

async function main() {
  if (!process.stdin.isTTY) throw new Error("Run this command in an interactive terminal.");
  process.stdout.write("Administrator password (hidden): ");
  const muted = new Writable({ write(_chunk, _encoding, callback) { callback(); } });
  const prompt = createInterface({ input: process.stdin, output: muted, terminal: true });
  let password: string;
  try { password = await prompt.question(""); }
  finally { prompt.close(); process.stdout.write("\n"); }
  if (password.length < 14 || password.length > 256) throw new Error("Use a password between 14 and 256 characters.");
  console.log(await hashPassword(password));
}

main().catch((error: Error) => { console.error(error.message); process.exitCode = 1; });
