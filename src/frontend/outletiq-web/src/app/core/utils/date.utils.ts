/**
 * Date helpers that work in the *local* time zone.
 *
 * Why not `new Date().toISOString().slice(0, 10)`? Because toISOString() is UTC:
 * a bill made at 01:00 IST on 21 Dec would get business date 20 Dec. A shop's
 * business day follows the wall clock at the till, so we format local parts.
 */
const pad = (value: number, length = 2): string => value.toString().padStart(length, '0');

/** Local date as `yyyy-MM-dd`. */
export function toIsoDate(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/** Local date as `yyMMdd`, used inside bill numbers. */
export function toCompactDate(date: Date): string {
  return `${pad(date.getFullYear() % 100)}${pad(date.getMonth() + 1)}${pad(date.getDate())}`;
}

/** Returns a new Date shifted by a number of days (negative = past). */
export function addDays(date: Date, days: number): Date {
  const copy = new Date(date);
  copy.setDate(copy.getDate() + days);
  return copy;
}

export function today(): string {
  return toIsoDate(new Date());
}

export function daysAgo(days: number): string {
  return toIsoDate(addDays(new Date(), -days));
}
