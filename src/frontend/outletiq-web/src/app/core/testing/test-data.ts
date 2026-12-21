import { CurrentUser, LoginResponse, SyncBillDto } from '../models';

/** Test data builders shared by unit tests. Not imported by application code. */
export function makeBill(
  id: string,
  billNumber = `PAT01-261220-D1-${id.padStart(4, '0')}`,
): SyncBillDto {
  return {
    id,
    outletId: 'outlet-1',
    billNumber,
    businessDate: '2026-12-20',
    billedAt: '2026-12-20T10:00:00.000Z',
    paymentMode: 'Cash',
    lines: [{ itemId: 'item-1', quantity: 1, unitPrice: 100, gstRate: 18 }],
  };
}

export function makeUser(overrides: Partial<CurrentUser> = {}): CurrentUser {
  return {
    id: 'user-1',
    userName: 'cashier.pat01',
    fullName: 'Test Cashier',
    role: 'Cashier',
    outlets: [{ id: 'outlet-1', code: 'PAT01', name: 'Patna Airport' }],
    ...overrides,
  };
}

export function makeLoginResponse(overrides: Partial<LoginResponse> = {}): LoginResponse {
  return {
    accessToken: 'jwt-token',
    expiresAt: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
    user: makeUser(),
    ...overrides,
  };
}
