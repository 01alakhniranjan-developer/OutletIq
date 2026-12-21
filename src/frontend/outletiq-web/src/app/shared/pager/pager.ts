import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

/** Previous/next pager for server-side paged tables (PagedResult<T>). */
@Component({
  selector: 'app-pager',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="pager">
      <span class="muted"
        >{{ totalCount() }} records · page {{ page() }} of {{ totalPages() }}</span
      >
      <div class="pager__buttons">
        <button
          type="button"
          class="btn btn--ghost btn--sm"
          [disabled]="page() <= 1"
          (click)="pageChange.emit(page() - 1)"
        >
          Previous
        </button>
        <button
          type="button"
          class="btn btn--ghost btn--sm"
          [disabled]="page() >= totalPages()"
          (click)="pageChange.emit(page() + 1)"
        >
          Next
        </button>
      </div>
    </div>
  `,
})
export class Pager {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly pageChange = output<number>();

  protected readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize())),
  );
}
