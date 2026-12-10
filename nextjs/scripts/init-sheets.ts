import { loadEnvConfig } from "@next/env";
import { initializeSheets } from "@/server/storage/store";

loadEnvConfig(process.cwd());

initializeSheets().then(created => {
  console.log(created ? "Created the Loyalty Store tab." : "The Loyalty Store tab is ready.");
}).catch((error: Error) => {
  console.error(error.message);
  process.exitCode = 1;
});
