/**
 * Rounds to 2 decimals, half away from zero.
 * Number.EPSILON fixes cases like 1.005 which is stored as 1.00499999... in binary.
 */
export function round2(value: number): number {
  return (Math.sign(value) * Math.round((Math.abs(value) + Number.EPSILON) * 100)) / 100;
}

const inrFormatter = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' });

/** Formats a number as Indian Rupees, e.g. 123456.5 -> "₹1,23,456.50". */
export function formatInr(value: number | null | undefined): string {
  return inrFormatter.format(value ?? 0);
}
