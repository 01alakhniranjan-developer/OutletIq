import { Injectable } from '@angular/core';
import { storage } from '../utils/storage';

interface DeviceInfo {
  /** Full UUID sent to the API as `deviceId`. */
  id: string;
  /** Short code used inside bill numbers, e.g. "D4F2A". */
  code: string;
}

const DEVICE_KEY = 'device';

/**
 * A stable identity for this browser/till. It is created once and kept in
 * localStorage, so every bill number made here carries the same device code.
 * Two tills at the same outlet therefore can never produce the same bill number.
 */
@Injectable({ providedIn: 'root' })
export class DeviceService {
  private readonly device: DeviceInfo = this.loadOrCreate();

  get deviceId(): string {
    return this.device.id;
  }

  get deviceCode(): string {
    return this.device.code;
  }

  private loadOrCreate(): DeviceInfo {
    const existing = storage.get<DeviceInfo | null>(DEVICE_KEY, null);
    if (existing?.id && existing.code) {
      return existing;
    }
    const id = crypto.randomUUID();
    const device: DeviceInfo = { id, code: 'D' + id.replace(/-/g, '').slice(0, 4).toUpperCase() };
    storage.set(DEVICE_KEY, device);
    return device;
  }
}
