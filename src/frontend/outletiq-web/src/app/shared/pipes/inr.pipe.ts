import { Pipe, PipeTransform } from '@angular/core';
import { formatInr } from '@core/utils/money.utils';

/** `{{ 1234.5 | inr }}` -> "₹1,234.50" (Indian digit grouping: 1,23,456). */
@Pipe({ name: 'inr' })
export class InrPipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    return formatInr(value);
  }
}
