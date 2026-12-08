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
    description: "At checkout, send the customer ID, full name, purchase amount, and order reference. In this demo, PURCHASE matches a published 10% rule. The customer spends 750 and earns 75 points.",
    handoff: "Send the same externalUserId to look up Alex Rivera’s name and points balance.",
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
      <section className={styles.notes} aria-labelledby="point-calculations">
        <h2 id="point-calculations">How a purchase becomes points</h2>
        <p className={styles.explanation}>Your app sends <code>customerAmount: 750</code> and <code>eventKey: "PURCHASE"</code>. LoyaltyDesk finds the published rule with that key in your shop and uses its type and value to calculate the points.</p>
        <dl>
          <div><dt>Flat · 20 points</dt><dd>Award 20 points every time the event happens. The purchase amount can vary.</dd></div>
          <div><dt>Percentage · 10%</dt><dd>Multiply the purchase amount by the rate and divide by 100. 750 × 10 ÷ 100 = <strong>75 points</strong>.</dd></div>
          <div><dt>Ratio · 10 per point</dt><dd>Divide the purchase amount by the configured amount per point. 750 ÷ 10 = <strong>75 points</strong>.</dd></div>
        </dl>
        <p className={styles.explanation}>LoyaltyDesk rounds down to whole points. A 10% rule applied to 755 earns 75 points.</p>
      </section>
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
