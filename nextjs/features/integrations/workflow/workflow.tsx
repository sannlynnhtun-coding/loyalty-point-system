"use client";

import { ArrowRight, Check, Clipboard, Code2, RotateCcw } from "lucide-react";
import { useState } from "react";
import { workflowCopy, type Language, type WorkflowCopy } from "@/features/integrations/workflow/workflow-copy";
import styles from "@/features/integrations/workflow/workflow.module.css";

export type Step = {
  method: "GET" | "POST";
  path: string;
  request?: unknown;
  response: unknown;
};

function CopyUrl({ url, copy }: { url: string; copy: WorkflowCopy }) {
  const [result, setResult] = useState<"copied" | "copyFailed">();
  return <button className={styles.copyUrl} type="button" onClick={async () => {
    try {
      await navigator.clipboard.writeText(url);
      setResult("copied");
    } catch {
      setResult("copyFailed");
    }
  }}>
    {result === "copied" ? <Check size={15} aria-hidden="true" /> : <Clipboard size={15} aria-hidden="true" />}
    <span aria-live="polite">{copy[result ?? "copyUrl"]}</span>
  </button>;
}

export function Workflow({ steps, apiOrigin, initialLanguage }: {
  steps: Step[];
  apiOrigin: string;
  initialLanguage: Language;
}) {
  const [language, setLanguage] = useState(initialLanguage);
  const copy = workflowCopy[language];
  const baseUrl = `${apiOrigin}/api/v1`;

  function changeLanguage(nextLanguage: Language) {
    const url = new URL(window.location.href);
    if (nextLanguage === "mm") url.searchParams.set("lang", "mm");
    else url.searchParams.delete("lang");
    window.history.replaceState(null, "", url);
    setLanguage(nextLanguage);
  }

  return <div className={styles.page} lang={language === "mm" ? "my" : "en"}>
    <header className={styles.topbar}>
      <div className={styles.topbarContent}>
        <a className={styles.brand} href="/api-reference">Loyalty<span>Desk</span></a>
        <nav aria-label={copy.nav}>
          <a href="/api-reference">{copy.reference}</a>
          <a href="#workflow-demo" aria-current="page">{copy.workflow}</a>
        </nav>
        <div className={styles.languages} role="group" aria-label={copy.language}>
          <button type="button" lang="en" aria-label="English" aria-pressed={language === "en"} onClick={() => changeLanguage("en")}>EN</button>
          <button type="button" lang="my" aria-label="မြန်မာ" aria-pressed={language === "mm"} onClick={() => changeLanguage("mm")}>MM</button>
        </div>
      </div>
    </header>
    <main className={styles.main}>
      <header className={styles.intro}>
        <h1>{copy.title}</h1>
        <p>{copy.intro}</p>
        <div className={styles.baseUrl}>
          <div><strong>{copy.baseUrl}</strong><code>{baseUrl}</code></div>
          <CopyUrl url={baseUrl} copy={copy} />
        </div>
      </header>
      <Simulator steps={steps} copy={copy} apiOrigin={apiOrigin} />
      <section className={styles.notes} aria-labelledby="point-calculations">
        <h2 id="point-calculations">{copy.calculations}</h2>
        <p className={styles.explanation}>{copy.calculationIntro}</p>
        <dl>{copy.rules.map(([title, details]) => <div key={title}><dt>{title}</dt><dd>{details}</dd></div>)}</dl>
        <p className={styles.explanation}>{copy.rounding}</p>
      </section>
      <section className={styles.notes} aria-labelledby="integration-notes">
        <h2 id="integration-notes">{copy.setup}</h2>
        <dl>{copy.setupNotes.map(([title, details]) => <div key={title}><dt>{title}</dt><dd>{details}</dd></div>)}</dl>
      </section>
    </main>
  </div>;
}

function Simulator({ steps, copy, apiOrigin }: { steps: Step[]; copy: WorkflowCopy; apiOrigin: string }) {
  const [selected, setSelected] = useState(0);
  const [completed, setCompleted] = useState(0);
  const step = steps[selected];
  const { title, description, handoff } = copy.steps[selected];
  const requestUrl = apiOrigin + step.path.replace("{externalUserId}", "customer-123");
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
        <h2 id="workflow-demo">{copy.simulator}</h2>
        <p>{copy.simulatorIntro}</p>
      </div>
      <button className={styles.secondary} type="button" disabled={completed === 0 && selected === 0}
        onClick={() => { setSelected(0); setCompleted(0); }}>
        <RotateCcw size={16} aria-hidden="true" /> {copy.reset}
      </button>
    </div>
    <ol className={styles.steps} aria-label={copy.stepList}>
      {steps.map(({ method, path }, index) => <li key={path}>
        <button type="button" aria-pressed={selected === index} onClick={() => setSelected(index)}>
          <span className={styles.stepNumber}>
            {index < completed ? <><Check size={15} aria-hidden="true" /><span className="sr-only">{copy.completed} {index + 1}</span></> : index + 1}
          </span>
          <span className={styles.stepLabel}>
            <strong>{copy.steps[index].title}</strong>
            <span className={styles.method} data-method={method}>{method}</span>
          </span>
        </button>
      </li>)}
    </ol>
    <div className={styles.panel}>
      <div className={styles.panelHeading}>
        <div>
          <h3>{title}</h3>
          <p>{description}</p>
        </div>
        <a className={styles.secondary} href={`/api-reference#${step.method}${step.path}`}>
          <Code2 size={16} aria-hidden="true" /> {copy.endpoint}
        </a>
      </div>
      <div className={styles.codeGrid}>
        <div className={styles.codeCard}>
          <h4>{copy.request}<CopyUrl key={requestUrl} url={requestUrl} copy={copy} /></h4>
          <div className={styles.requestPath}>
            <span className={styles.method} data-method={step.method}>{step.method}</span>
            <code>{requestUrl}</code>
          </div>
          {step.request === undefined ? <p>{copy.noBody}</p> : <pre tabIndex={0} aria-label={copy.requestJson}>{JSON.stringify(step.request, null, 2)}</pre>}
        </div>
        <div className={styles.codeCard}>
          <h4>{copy.response} <span className={styles.status}>200 OK</span></h4>
          <pre tabIndex={0} aria-label={copy.responseJson}>{JSON.stringify(step.response, null, 2)}</pre>
        </div>
      </div>
      {selected === 0 && <section className={styles.fieldRequirements} aria-labelledby="award-fields">
        <h4 id="award-fields">{copy.awardFieldsTitle}</h4>
        <p>{copy.awardHeaders}</p>
        <div className={styles.fieldTableScroll}>
          <table>
            <thead><tr><th scope="col">{copy.fieldName}</th><th scope="col">{copy.fieldRequirement}</th><th scope="col">{copy.fieldDetails}</th></tr></thead>
            <tbody>{copy.awardFields.map(([field, required, details]) => <tr key={field}>
              <th scope="row"><code>{field}</code></th><td>{required ? copy.required : copy.optional}</td><td>{details}</td>
            </tr>)}</tbody>
          </table>
        </div>
      </section>}
      <p className={styles.handoff}><ArrowRight size={17} aria-hidden="true" /> {handoff}</p>
      <div className={styles.simulationFooter}>
        <div role="status" aria-live="polite" className={styles.result}>
          <span><strong>{claimed ? "25" : completed ? "75" : "0"}</strong> {copy.points}</span>
          <span><strong>{claimed ? "9" : "10"}</strong> {copy.stock}</span>
          {claimed && <span className={styles.confirmed}><Check size={16} aria-hidden="true" /> {copy.reserved}</span>}
        </div>
        {!claimed && <button className={styles.primary} type="button" onClick={advance}>
          {next ? copy.run : `${copy.goTo} ${nextStep + 1}`} <ArrowRight size={16} aria-hidden="true" />
        </button>}
      </div>
    </div>
  </section>;
}
