import type { Metadata } from "next";
import { apiOrigin, openApiDocument } from "@/features/integrations/openapi";
import { Workflow, type Step } from "@/features/integrations/workflow/workflow";

export const metadata: Metadata = {
  title: "Integration workflow | LoyaltyDesk API",
  description: "Follow a loyalty purchase from awarding points through a reward claim.",
};

const [award, lookup, rewards, claim] = [
  openApiDocument.paths["/api/v1/events/process"].post,
  openApiDocument.paths["/api/v1/accounts/lookup/{externalUserId}"].get,
  openApiDocument.paths["/api/v1/rewards/active"].get,
  openApiDocument.paths["/api/v1/redemption/claim"].post,
];
const json = "application/json";

const steps: Step[] = [
  {
    method: "POST",
    path: "/api/v1/events/process",
    request: award.requestBody.content[json].example,
    response: award.responses[200].content[json].example,
  },
  {
    method: "GET",
    path: "/api/v1/accounts/lookup/{externalUserId}",
    response: lookup.responses[200].content[json].example,
  },
  {
    method: "GET",
    path: "/api/v1/rewards/active",
    response: rewards.responses[200].content[json].example,
  },
  {
    method: "POST",
    path: "/api/v1/redemption/claim",
    request: claim.requestBody.content[json].example,
    response: claim.responses[200].content[json].example,
  },
];

export default async function ApiWorkflowPage({ searchParams }: {
  searchParams: Promise<{ lang?: string | string[] }>;
}) {
  const { lang } = await searchParams;
  return <Workflow steps={steps} apiOrigin={apiOrigin} initialLanguage={lang === "mm" ? "mm" : "en"} />;
}
