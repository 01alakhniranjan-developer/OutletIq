import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { makeLoginResponse, makeUser } from '@core/testing/test-data';
import { Shell } from '../layout/shell';
import { AiPage } from './ai/ai-page';
import { ItemsPage } from './admin/items-page';
import { OutletsPage } from './admin/outlets-page';
import { PricesPage } from './admin/prices-page';
import { UsersPage } from './admin/users-page';
import { AuditPage } from './audit/audit-page';
import { BillsPage } from './bills/bills-page';
import { DashboardPage } from './dashboard/dashboard-page';
import { DayClosePage } from './day-close/day-close-page';
import { LoginPage } from './login/login-page';
import { StockPage } from './stock/stock-page';

/**
 * Smoke test: every page renders for an Admin without template or DI errors,
 * and calls the endpoints we expect on first load.
 */
describe('pages (smoke)', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    localStorage.setItem(
      'outletiq.session',
      JSON.stringify(
        makeLoginResponse({
          user: makeUser({ role: 'Admin', userName: 'admin', fullName: 'Admin User' }),
        }),
      ),
    );
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  const cases: [string, Type<unknown>, string[]][] = [
    ['LoginPage', LoginPage, []],
    ['Shell', Shell, []],
    [
      'DashboardPage',
      DashboardPage,
      [
        '/api/reports/sales-summary',
        '/api/reports/top-outlets',
        '/api/reports/top-items',
        '/api/reports/weekly-comparison',
      ],
    ],
    ['BillsPage', BillsPage, ['/api/bills']],
    ['StockPage', StockPage, ['/api/stock', '/api/stock/low']],
    ['DayClosePage', DayClosePage, ['/api/day-close/preview', '/api/day-close']],
    ['AiPage', AiPage, []],
    ['OutletsPage', OutletsPage, ['/api/outlets']],
    ['ItemsPage', ItemsPage, ['/api/items', '/api/categories']],
    ['PricesPage', PricesPage, ['/api/items']],
    ['UsersPage', UsersPage, ['/api/users', '/api/outlets']],
    ['AuditPage', AuditPage, ['/api/audit']],
  ];

  for (const [name, component, urls] of cases) {
    it(`${name} renders and requests ${urls.join(', ') || 'nothing'}`, async () => {
      const fixture = TestBed.createComponent(component);
      await fixture.whenStable();

      expect((fixture.nativeElement as HTMLElement).textContent?.length).toBeGreaterThan(0);
      for (const url of urls) {
        expect(http.match((r) => r.url === url).length).toBeGreaterThan(0);
      }
    });
  }
});
