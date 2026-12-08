import { ApiReference } from "@scalar/nextjs-api-reference";

export const dynamic = "force-static";

const renderReference = ApiReference({
  url: "/openapi.json",
  pageTitle: "LoyaltyDesk API Reference",
  theme: "purple",
  cdn: "https://cdn.jsdelivr.net/npm/@scalar/api-reference@1.87.0",
  defaultHttpClient: "custom/bash",
  showDeveloperTools: "never",
  agent: { disabled: true },
  persistAuth: false,
  telemetry: false,
});

export async function GET() {
  const response = renderReference();
  const html = await response.text();
  // Scalar serves a standalone document, so root-layout metadata is unavailable here.
  const icon = '<link rel="icon" type="image/png" sizes="32x32" href="/loyaltydesk-tab.png">';
  return new Response(html.replace("</head>", icon + "</head>"), { headers: response.headers });
}
