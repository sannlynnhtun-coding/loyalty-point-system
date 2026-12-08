"use client";

import { ArrowRight, Check, Code2, RotateCcw } from "lucide-react";
import { useState } from "react";
import styles from "./workflow.module.css";

export type Step = {
  title: string;
  method: "GET" | "POST";
  path: string;
  description: string;
  handoff: string;
  request?: unknown;
  response: unknown;
};

export function Workflow({ steps }: { steps: Step[] }) {
  const [selected, setSelected] = useState(0);
  const [completed, setCompleted] = useState(0);
  const step = steps[selected];
  const claimed = completed === steps.length;
  const next = selected === completed;
  const nextStep = Math.min(completed, steps.length - 1);

  function advance() {
    if (!next) {
      setSelected(nextStep);
      return;
    }
    setCompleted(completed + 1);
    setSelected(Math.min(completed + 1, steps.length - 1));
  }

  return <section aria-labelledby="workflow-demo">
    <div className={styles.sectionHeading}>
      <div>
        <h2 id="workflow-demo">Workflow simulator</h2>
        <p>Run the steps in order with sample data in your browser. You can inspect any step at any time.</p>
      </div>
      <button className={styles.secondary} type="button" disabled={completed === 0 && selected === 0}
        onClick={() => { setSelected(0); setCompleted(0); }}>
        <RotateCcw size={16} aria-hidden="true" /> Reset demo
      </button>
    </div>
    <ol className={styles.steps} aria-label="Workflow steps">
      {steps.map(({ method, title }, index) => <li key={title}>
        <button type="button" aria-pressed={selected === index} onClick={() => setSelected(index)}>
          <span className={styles.stepNumber}>
            {index < completed ? <><Check size={15} aria-hidden="true" /><span className="sr-only">Completed step {index + 1}</span></> : index + 1}
          </span>
          <span><strong>{title}</strong><span className={styles.method} data-method={method}>{method}</span></span>
        </button>
      </li>)}
    </ol>
    <div className={styles.panel}>
      <div className={styles.panelHeading}>
        <div>
          <h3>{step.title}</h3>
          <p>{step.description}</p>
        </div>
        <a className={styles.secondary} href={`/api-reference#${step.method}${step.path}`}>
          <Code2 size={16} aria-hidden="true" /> Endpoint reference
        </a>
      </div>
      <div className={styles.codeGrid}>
        <div className={styles.codeCard}>
          <h4>Request</h4>
          <div className={styles.requestPath}><span className={styles.method} data-method={step.method}>{step.method}</span>
            <code>{step.path.replace("{externalUserId}", "customer-123")}</code>
          </div>
          {step.request === undefined ? <p>No request body</p> : <pre tabIndex={0} aria-label="Request JSON">{JSON.stringify(step.request, null, 2)}</pre>}
        </div>
        <div className={styles.codeCard}>
          <h4>Example response <span className={styles.status}>200 OK</span></h4>
          <pre tabIndex={0} aria-label="Response JSON">{JSON.stringify(step.response, null, 2)}</pre>
        </div>
      </div>
      <p className={styles.handoff}><ArrowRight size={17} aria-hidden="true" /> {step.handoff}</p>
      <div className={styles.simulationFooter}>
        <div role="status" aria-live="polite" className={styles.result}>
          <span><strong>{claimed ? "25" : completed ? "75" : "0"}</strong> points</span>
          <span><strong>{claimed ? "9" : "10"}</strong> rewards in stock</span>
          {claimed && <span className={styles.confirmed}><Check size={16} aria-hidden="true" /> Reward reserved</span>}
        </div>
        {!claimed && <button className={styles.primary} type="button" onClick={advance}>
          {next ? "Run sample step" : `Go to step ${nextStep + 1}`} <ArrowRight size={16} aria-hidden="true" />
        </button>}
      </div>
    </div>
  </section>;
}
