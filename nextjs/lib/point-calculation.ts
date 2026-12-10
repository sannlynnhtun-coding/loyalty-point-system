import Decimal from "decimal.js";

export type CalculationType = "Ratio" | "Flat" | "Percentage";

export function calculatePointValue(type: CalculationType, value: number, purchaseAmount: number) {
  const amount = new Decimal(purchaseAmount);
  return type === "Ratio" ? amount.div(value) :
    type === "Percentage" ? amount.mul(value).div(100) : new Decimal(value);
}

export function calculatePoints(type: CalculationType, value: number, purchaseAmount: number) {
  return calculatePointValue(type, value, purchaseAmount).floor().toNumber();
}
