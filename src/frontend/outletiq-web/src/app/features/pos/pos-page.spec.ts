import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CatalogItemDto } from '@core/models';
import { OfflineQueueService } from '@core/offline/offline-queue.service';
import { makeLoginResponse } from '@core/testing/test-data';
import { PosPage } from './pos-page';

const catalog: CatalogItemDto[] = [
  {
    itemId: 'i1',
    sku: 'TEA',
    name: 'Masala Tea',
    categoryName: 'Beverages',
    price: 20,
    gstRate: 5,
    unit: 'cup',
    stockQuantity: 50,
  },
  {
    itemId: 'i2',
    sku: 'SAND',
    name: 'Veg Sandwich',
    categoryName: 'Snacks',
    price: 100,
    gstRate: 18,
    unit: 'pcs',
    stockQuantity: 5,
  },
];

describe('PosPage', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    // Signed-in cashier with one outlet.
    localStorage.setItem('outletiq.session', JSON.stringify(makeLoginResponse()));
    TestBed.configureTestingModule({
      imports: [PosPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  async function render() {
    const fixture = TestBed.createComponent(PosPage);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  const itemButtons = (element: HTMLElement) =>
    Array.from(element.querySelectorAll<HTMLButtonElement>('.pos__item'));

  it('loads the catalog, caches it, bills two items and queues the bill', async () => {
    const { fixture, element } = await render();

    http
      .expectOne((r) => r.url === '/api/pos/catalog' && r.params.get('outletId') === 'outlet-1')
      .flush(catalog);
    await fixture.whenStable();
    expect(itemButtons(element).length).toBe(2);
    expect(localStorage.getItem('outletiq.catalog.outlet-1')).toContain('Masala Tea');

    itemButtons(element)[0].click(); // tea
    itemButtons(element)[0].click(); // tea again -> qty 2
    itemButtons(element)[1].click(); // sandwich
    await fixture.whenStable();
    expect(element.querySelector('.totals')?.textContent).toContain('160.00'); // 42 + 118

    const save = Array.from(element.querySelectorAll('button')).find(
      (b) => b.textContent?.trim() === 'Save bill',
    )!;
    save.click();
    await fixture.whenStable();

    const queue = TestBed.inject(OfflineQueueService);
    expect(queue.pendingCount()).toBe(1);
    expect(queue.pending()[0].bill.billNumber).toMatch(/^PAT01-\d{6}-D[0-9A-F]{4}-0001$/);
    expect(element.textContent).toContain('Last bill: PAT01-');

    // Saving tries an immediate sync; answer it so the outbox empties.
    const sync = http.expectOne('/api/sync/bills');
    sync.flush({
      results: [{ id: queue.pending()[0].bill.id, billNumber: 'x', status: 'Created' }],
    });
    expect(queue.pendingCount()).toBe(0);
  });

  it('falls back to the cached catalog when offline', async () => {
    localStorage.setItem(
      'outletiq.catalog.outlet-1',
      JSON.stringify({ savedAt: '2026-12-20T08:00:00.000Z', items: catalog }),
    );
    const { fixture, element } = await render();

    http
      .expectOne('/api/pos/catalog?outletId=outlet-1')
      .error(new ProgressEvent('error'), { status: 0 });
    await fixture.whenStable();

    expect(itemButtons(element).length).toBe(2);
    expect(element.textContent).toContain('Offline catalog');
  });

  it('filters items by category and search text', async () => {
    const { fixture, element } = await render();
    http.expectOne('/api/pos/catalog?outletId=outlet-1').flush(catalog);
    await fixture.whenStable();

    const snacks = Array.from(element.querySelectorAll<HTMLButtonElement>('.chip')).find(
      (c) => c.textContent?.trim() === 'Snacks',
    )!;
    snacks.click();
    await fixture.whenStable();
    expect(itemButtons(element).map((b) => b.querySelector('strong')?.textContent)).toEqual([
      'Veg Sandwich',
    ]);

    const search = element.querySelector<HTMLInputElement>('input[type=search]')!;
    search.value = 'tea';
    search.dispatchEvent(new Event('input'));
    await fixture.whenStable();
    expect(itemButtons(element).length).toBe(0); // tea is not a snack
  });
});
