import { TestBed } from '@angular/core/testing';
import { BillNumberService, formatBillNumber } from './bill-number.service';
import { DeviceService } from './device.service';

describe('bill numbers', () => {
  describe('formatBillNumber', () => {
    it('follows {OUTLET}-{yyMMdd}-{DEVICE}-{seq4}', () => {
      expect(formatBillNumber('PAT01', new Date(2026, 11, 20, 10, 30), 'D1', 7)).toBe(
        'PAT01-261220-D1-0007',
      );
    });

    it('upper-cases codes and keeps sequences above 9999 intact', () => {
      expect(formatBillNumber('pat01', new Date(2027, 0, 5), 'dab12', 12345)).toBe(
        'PAT01-270105-DAB12-12345',
      );
    });
  });

  describe('BillNumberService', () => {
    let service: BillNumberService;

    beforeEach(() => {
      localStorage.clear();
      TestBed.configureTestingModule({
        providers: [
          { provide: DeviceService, useValue: { deviceCode: 'DTEST', deviceId: 'device-1' } },
        ],
      });
      service = TestBed.inject(BillNumberService);
    });

    it('increments the sequence within the same day', () => {
      const day = new Date(2026, 11, 20, 9, 0);
      expect(service.next('PAT01', day)).toBe('PAT01-261220-DTEST-0001');
      expect(service.next('PAT01', day)).toBe('PAT01-261220-DTEST-0002');
    });

    it('restarts at 0001 on a new day', () => {
      service.next('PAT01', new Date(2026, 11, 20, 23, 59));
      expect(service.next('PAT01', new Date(2026, 11, 21, 0, 1))).toBe('PAT01-261221-DTEST-0001');
    });

    it('survives a reload because the counter is kept in localStorage', () => {
      const day = new Date(2026, 11, 20);
      service.next('PAT01', day);

      // A new service instance simulates reopening the app.
      const reopened = TestBed.runInInjectionContext(() => new BillNumberService());
      expect(reopened.next('PAT01', day)).toBe('PAT01-261220-DTEST-0002');
    });
  });
});

describe('DeviceService', () => {
  beforeEach(() => localStorage.clear());

  it('creates a stable device id and a short D-prefixed code', () => {
    const first = new DeviceService();
    const second = new DeviceService();

    expect(first.deviceCode).toMatch(/^D[0-9A-F]{4}$/);
    expect(second.deviceId).toBe(first.deviceId);
    expect(second.deviceCode).toBe(first.deviceCode);
  });
});
