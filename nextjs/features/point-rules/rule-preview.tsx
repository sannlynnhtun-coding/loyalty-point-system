import { calculatePointValue, type CalculationType } from "@/domain/points/calculation";

const formulas = {
  Ratio: "Points = floor(purchase amount ÷ rule value)",
  Percentage: "Points = floor(purchase amount × rule value ÷ 100)",
  Flat: "Points = floor(rule value)",
};

export function RulePreview({ values }: { values: Record<string, string> }) {
  const type = (values.calculationType || "Ratio") as CalculationType;
  const value = Number(values.value);
  const amount = Number(values.previewAmount);
  const validRule = values.value?.trim() && Number.isFinite(value) && value > 0 && value <= 2147483647;
  const validAmount = values.previewAmount?.trim() && Number.isFinite(amount) && amount >= 0;
  const valid = validRule && (type === "Flat" || validAmount);
  const raw = valid ? calculatePointValue(type, value, amount) : null;
  const earned = raw?.floor().toNumber() ?? null;
  const displayedRaw = raw?.toDecimalPlaces(8);
  const comparison = raw && displayedRaw?.equals(raw) ? "=" : "≈";
  const expression = type === "Flat" ? `${value}` : type === "Ratio" ? `${amount} ÷ ${value}` : `${amount} × ${value} ÷ 100`;
  const result = earned?.toLocaleString("en-US");
  const example = type === "Flat" ? `Each event earns ${result} points, regardless of the purchase amount.` :
    type === "Ratio" ? `For a purchase of ${amount}, every ${value} spent earns 1 point. The customer earns ${result} whole points.` :
      `For a purchase of ${amount} at ${value}%, the customer earns ${result} whole points.`;

  return <section className="rule-preview" aria-label="Points calculation preview" aria-live="polite" aria-atomic="true">
    <strong>Live calculation</strong>
    <div><small>Formula</small><p>{formulas[type]}</p></div>
    {earned === null ? <p className="muted">{!validRule ? "Enter a rule value greater than zero." : "Enter a purchase amount of zero or more."}</p> :
      <>
        <div><small>Calculation with your values</small><p>{expression} {comparison} {displayedRaw?.toString()}</p></div>
        <div><small>Result after rounding down</small><output>floor({raw?.toString()}) = <strong>{result} points</strong></output></div>
        <div><small>Example with your values</small><p>{example}</p></div>
        {earned > 2147483647 && <p className="muted">This result exceeds the supported points limit.</p>}</>}
    <small>Fractional points are rounded down. Preview only; no points are awarded.{type === "Flat" && " Purchase amount does not affect a Flat rule."}</small>
  </section>;
}
