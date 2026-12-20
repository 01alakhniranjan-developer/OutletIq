import { calculateLine, calculateTotals, CartLine } from './cart-math';

const line = (unitPrice: number, quantity: number, gstRate: number): CartLine => ({
  itemId: `${unitPrice}-${gstRate}`,
  name: 'Item',
  unit: 'pcs',
  unitPrice,
  quantity,
  gstRate,
});

describe('cart math', () => {
  describe('calculateLine', () => {
    it('multiplies price by quantity and adds GST', () => {
      expect(calculateLine({ unitPrice: 100, quantity: 2, gstRate: 18 })).toEqual({
        taxable: 200,
        tax: 36,
        total: 236,
      });
    });

    it('handles zero-rated items', () => {
      expect(calculateLine({ unitPrice: 45.5, quantity: 3, gstRate: 0 })).toEqual({
        taxable: 136.5,
        tax: 0,
        total: 136.5,
      });
    });

    it('rounds tax to 2 decimals, half up', () => {
      // 33.33 * 5% = 1.6665 -> 1.67
      expect(calculateLine({ unitPrice: 33.33, quantity: 1, gstRate: 5 }).tax).toBe(1.67);
    });

    it('avoids binary floating point surprises', () => {
      // 0.1 * 3 is 0.30000000000000004 in JavaScript
      expect(calculateLine({ unitPrice: 0.1, quantity: 3, gstRate: 0 }).taxable).toBe(0.3);
    });

    it('supports fractional quantities (loose items sold by kg)', () => {
      expect(calculateLine({ unitPrice: 80, quantity: 0.25, gstRate: 5 })).toEqual({
        taxable: 20,
        tax: 1,
        total: 21,
      });
    });
  });

  describe('calculateTotals', () => {
    it('returns zeros for an empty cart', () => {
      expect(calculateTotals([])).toEqual({
        itemCount: 0,
        subTotal: 0,
        taxTotal: 0,
        grandTotal: 0,
      });
    });

    it('sums lines with different GST rates', () => {
      const totals = calculateTotals([line(100, 2, 18), line(50, 1, 5), line(20, 3, 0)]);

      expect(totals.itemCount).toBe(6);
      expect(totals.subTotal).toBe(310); // 200 + 50 + 60
      expect(totals.taxTotal).toBe(38.5); // 36 + 2.5 + 0
      expect(totals.grandTotal).toBe(348.5);
    });

    it('grand total always equals subtotal + tax', () => {
      const totals = calculateTotals([line(19.99, 7, 12), line(4.49, 13, 28), line(0.33, 3, 18)]);
      expect(totals.grandTotal).toBeCloseTo(totals.subTotal + totals.taxTotal, 10);
    });
  });
});
