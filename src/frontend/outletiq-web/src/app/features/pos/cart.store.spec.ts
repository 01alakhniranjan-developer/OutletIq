import { TestBed } from '@angular/core/testing';
import { CatalogItemDto } from '@core/models';
import { CartStore } from './cart.store';

const item = (id: string, price: number, gstRate = 18): CatalogItemDto => ({
  itemId: id,
  sku: id.toUpperCase(),
  name: `Item ${id}`,
  categoryName: 'General',
  price,
  gstRate,
  unit: 'pcs',
  stockQuantity: 10,
});

describe('CartStore', () => {
  let cart: CartStore;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [CartStore] });
    cart = TestBed.inject(CartStore);
  });

  it('adds a new line and increments an existing one', () => {
    cart.add(item('a', 100));
    cart.add(item('a', 100));
    cart.add(item('b', 50, 5));

    expect(cart.lines().map((l) => [l.itemId, l.quantity])).toEqual([
      ['a', 2],
      ['b', 1],
    ]);
    expect(cart.totals().grandTotal).toBe(236 + 52.5);
  });

  it('removes a line when its quantity reaches zero', () => {
    cart.add(item('a', 100));
    cart.changeQuantity('a', -1);

    expect(cart.isEmpty()).toBe(true);
    expect(cart.totals().grandTotal).toBe(0);
  });

  it('recomputes totals reactively after clear()', () => {
    cart.add(item('a', 10));
    expect(cart.totals().itemCount).toBe(1);

    cart.clear();
    expect(cart.totals().itemCount).toBe(0);
  });
});
