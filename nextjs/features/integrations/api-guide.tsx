"use client";

import { DataTable } from "@/shared/components/elements";

import { ExternalLink } from "lucide-react";

export function ApiGuide() {
  return <div className="api-guide">
    <div>
      <a className="button primary" href="/api-reference" target="_blank" rel="noopener noreferrer">
        Open API reference <ExternalLink size={16} aria-hidden="true" />
      </a>{" "}
      <a className="button" href="/api-workflow" target="_blank" rel="noopener noreferrer">
        Workflow simulator <ExternalLink size={16} aria-hidden="true" />
      </a>
    </div>
    <p>Send <code>x-system-id</code> and <code>x-api-key</code> on each integration request. Find the credentials in Systems.</p>
    <DataTable headings={["Method", "Endpoint", "Use"]}>{[
      ["POST", "/api/v1/events/process", "Award points using a published rule."],
      ["GET", "/api/v1/accounts/lookup/{externalUserId}", "Read a customer balance."],
      ["GET", "/api/v1/rewards/active", "List active rewards."],
      ["POST", "/api/v1/redemption/claim", "Reserve a reward and deduct points."],
    ].map(([method, path, use]) => <tr key={path}><td><code>{method}</code></td><td><code>{path}</code></td><td>{use}</td></tr>)}</DataTable>
    <p>Reuse the same <code>referenceId</code> when retrying an award or claim. Use a new reference for each intentional transaction.</p>
  </div>;
}
