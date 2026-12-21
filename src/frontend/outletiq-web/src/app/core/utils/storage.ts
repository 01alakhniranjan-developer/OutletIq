/**
 * Tiny typed wrapper around localStorage.
 *
 * - Every key gets the same prefix so we never collide with other apps on the same origin.
 * - JSON parse errors (a corrupted or hand-edited value) return the fallback instead of
 *   crashing the app at start-up, which matters for an offline POS.
 */
const PREFIX = 'outletiq.';

export const storage = {
  get<T>(key: string, fallback: T): T {
    try {
      const raw = localStorage.getItem(PREFIX + key);
      return raw === null ? fallback : (JSON.parse(raw) as T);
    } catch {
      return fallback;
    }
  },

  set<T>(key: string, value: T): void {
    localStorage.setItem(PREFIX + key, JSON.stringify(value));
  },

  remove(key: string): void {
    localStorage.removeItem(PREFIX + key);
  },
};
