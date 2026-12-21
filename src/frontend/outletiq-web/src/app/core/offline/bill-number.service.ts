import { inject, Injectable } from '@angular/core';
import { toCompactDate } from '../utils/date.utils';
import { storage } from '../utils/storage';
import { DeviceService } from './device.service';

interface SequenceState {
  /** Day the counter belongs to, as yyMMdd. */
  day: string;
  last: number;
}

const SEQUENCE_KEY = 'billSequence';

/**
 * Pure formatter: `{OUTLETCODE}-{yyMMdd}-{DEVICECODE}-{seq 4 digits}`,
 * e.g. PAT01-261220-D4F2A-0007. Kept separate from the stateful service so it is trivial to test.
 */
export function formatBillNumber(
  outletCode: string,
  date: Date,
  deviceCode: string,
  sequence: number,
): string {
  return `${outletCode.toUpperCase()}-${toCompactDate(date)}-${deviceCode.toUpperCase()}-${sequence
    .toString()
    .padStart(4, '0')}`;
}

/**
 * Generates bill numbers offline. The running sequence is stored per device per day,
 * so it restarts at 0001 every morning and survives page reloads. Because the device
 * code is part of the number, no server round trip is needed to keep numbers unique.
 */
@Injectable({ providedIn: 'root' })
export class BillNumberService {
  private readonly device = inject(DeviceService);

  next(outletCode: string, now: Date = new Date()): string {
    const day = toCompactDate(now);
    const state = storage.get<SequenceState>(SEQUENCE_KEY, { day, last: 0 });
    const sequence = state.day === day ? state.last + 1 : 1;
    storage.set<SequenceState>(SEQUENCE_KEY, { day, last: sequence });
    return formatBillNumber(outletCode, now, this.device.deviceCode, sequence);
  }
}
