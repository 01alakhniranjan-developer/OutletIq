import { round2 } from '@core/utils/money.utils';

/** One line in the POS cart. Prices exclude GST, as in the catalog. */
export interface CartLine {
  itemId: string;
  name: string;
  unit: string;
  unitPrice: number;
  gstRate: number;
  quantity: number;
}

export interface LineAmounts {
  /** unitPrice × quantity, before tax. */
  taxable: number;
  tax: number;
  total: number;
}

export interface CartTotals {
  /** Total quantity of all lines. */
  itemCount: number;
  subTotal: number;
  taxTotal: number;
  grandTotal: number;
}

/**
 * Pure calculation functions, kept outside any component or service so they can be
 * unit-tested without TestBed and reused (POS screen, receipt, future reports).
 *
 * GST is calculated and rounded per line (common Indian invoice practice), then
 * the rounded line values are summed. The server recalculates everything from the
 * lines anyway; these numbers are what the cashier sees and tells the customer.
 */
export function calculateLine(
  line: Pick<CartLine, 'unitPrice' | 'gstRate' | 'quantity'>,
): LineAmounts {
  const taxable = round2(line.unitPrice * line.quantity);
  const tax = round2((taxable * line.gstRate) / 100);
  return { taxable, tax, total: round2(taxable + tax) };
}

export function calculateTotals(lines: readonly CartLine[]): CartTotals {
  return lines.reduce<CartTotals>(
    (totals, line) => {
      const amounts = calculateLine(line);
      return {
        itemCount: totals.itemCount + line.quantity,
        subTotal: round2(totals.subTotal + amounts.taxable),
        taxTotal: round2(totals.taxTotal + amounts.tax),
        grandTotal: round2(totals.grandTotal + amounts.total),
      };
    },
    { itemCount: 0, subTotal: 0, taxTotal: 0, grandTotal: 0 },
  );
}
