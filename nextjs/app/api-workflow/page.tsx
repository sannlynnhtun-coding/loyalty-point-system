import type { Metadata } from "next";
import { openApiDocument } from "@/lib/openapi";
import { Workflow, type Step } from "./workflow";
import styles from "./workflow.module.css";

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
    title: "Award points",
    method: "POST",
    path: "/api/v1/events/process",
    description: "After checkout, send the customer ID, a published event key, and an order reference. This example earns 75 points.",
    handoff: "Keep externalUserId for the balance check and reward claim.",
    request: award.requestBody.content[json].example,
    response: award.responses[200].content[json].example,
  },
  {
    title: "Look up balance",
    method: "GET",
    path: "/api/v1/accounts/lookup/{externalUserId}",
    description: "When the customer opens their loyalty balance, look up the same customer ID and display currentBalance.",
    handoff: "Use currentBalance to show which rewards the customer can afford.",
    response: lookup.responses[200].content[json].example,
  },
  {
    title: "List rewards",
    method: "GET",
    path: "/api/v1/rewards/active",
    description: "Load your active rewards. In this example, the free coffee costs 50 points and has 10 units in stock.",
    handoff: "Pass the selected reward's id as rewardId in the claim request.",
    response: rewards.responses[200].content[json].example,
  },
  {
    title: "Claim reward",
    method: "POST",
    path: "/api/v1/redemption/claim",
    description: "Submit the customer ID, selected reward ID, and a claim reference. The API reserves the reward and deducts 50 points.",
    handoff: "Call the balance endpoint again to show the updated balance of 25 points.",
    request: claim.requestBody.content[json].example,
    response: claim.responses[200].content[json].example,
  },
];

export default function ApiWorkflowPage() {
  return <div className={styles.page}>
    <header className={styles.topbar}>
      <div className={styles.topbarContent}>
        <a className={styles.brand} href="/api-reference">Loyalty<span>Desk</span></a>
        <nav aria-label="API documentation">
          <a href="/api-reference">API reference</a>
          <a href="/api-workflow" aria-current="page">Workflow</a>
        </nav>
      </div>
    </header>
    <main className={styles.main}>
      <header className={styles.intro}>
        <h1>From purchase to reward</h1>
        <p>Follow a checkout through the LoyaltyDesk API. See which fields to send, what comes back, and how each request uses the result of the previous step.</p>
      </header>
      <Workflow steps={steps} />
      <section className={styles.notes} aria-labelledby="integration-notes">
        <h2 id="integration-notes">Before connecting your shop</h2>
        <dl>
          <div><dt>Get your credentials</dt><dd>Send <code>x-system-id</code> and <code>x-api-key</code> with every call. Find both under <strong>Systems</strong> and keep the key on your server.</dd></div>
          <div><dt>Configure a point rule and reward</dt><dd>Publish a rule for your purchase event and create an active reward with stock. Use your own event key and reward ID.</dd></div>
          <div><dt>Make retries safe</dt><dd>Reuse the same <code>referenceId</code> when retrying an award or claim. Use a new reference for each new order or claim.</dd></div>
        </dl>
      </section>
    </main>
  </div>;
}
