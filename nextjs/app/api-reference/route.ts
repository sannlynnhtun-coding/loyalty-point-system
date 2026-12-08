import { ApiReference } from "@scalar/nextjs-api-reference";

export const dynamic = "force-static";

export const GET = ApiReference({
  url: "/openapi.json",
  pageTitle: "LoyaltyDesk API Reference",
  favicon: "/favicon.ico",
  theme: "purple",
  cdn: "https://cdn.jsdelivr.net/npm/@scalar/api-reference@1.87.0",
  defaultHttpClient: "custom/bash",
  showDeveloperTools: "never",
  agent: { disabled: true },
  persistAuth: false,
  telemetry: false,
});
