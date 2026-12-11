import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { Alert } from '../../../component/alert/alert';
import { Modal } from '../../../component/modal/modal';
import { Pagination } from '../../../component/pagination/pagination';
import { QuotationsService } from '../../../services/quotations/quotations.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { PagedResult } from '../../../shared/interfaces/api.interface';
import type { QuotationUpdate } from '../../../shared/interfaces/sale.interface';
import { formatDateTime } from '../../../shared/utils/format';

const PAGE_SIZE = 20;

/**
 * "View All Updates" pop-up of a quotation or order: every update (generated, tracking status, approved / rejected) and comment, newest first,
 * a page at a time (dbo.usp_QuotationUpdate_GetPaged). Used on the sale page and in each row of Order forms / Quotations.
 */
@Component({
  selector: 'app-sale-updates-modal',
  imports: [Alert, Modal, Pagination],
  template: `
    <app-modal [title]="'All updates of ' + name()" size="xl" (closed)="closed.emit()">
      <div class="stack-sm" style="padding: 1rem 1.25rem">
        @if (error()) { <app-alert kind="error">{{ error() }}</app-alert> }
        <div class="table-wrap">
          <table class="data-table">
            <thead><tr><th>#</th><th>When</th><th>By</th><th>Update</th><th>From</th><th>To</th></tr></thead>
            <tbody>
              @for (u of page()?.items ?? []; track u.id; let i = $index) {
                <tr>
                  <td class="text-muted">{{ ((page()!.page - 1) * page()!.pageSize) + i + 1 }}</td>
                  <td style="white-space: nowrap">{{ when(u.createdAtUtc) }}</td>
                  <td>{{ u.byName }}</td>
                  @switch (u.kind) {
                    @case ('Comment') { <td class="font-medium">Comment</td><td></td><td class="su-comment">{{ u.newValue }}</td> }
                    @case ('Tracking') { <td class="font-medium">Tracking status</td><td>{{ u.oldValue ?? '-' }}</td><td>{{ u.newValue }}</td> }
                    @case ('Status') {
                      <td class="font-medium">Quotation status</td>
                      <td>{{ u.oldValue ?? '-' }}</td>
                      <td>{{ u.newValue }}{{ u.note ? ' (order ' + u.note + ')' : '' }}</td>
                    }
                    @default { <td class="font-medium">Quotation generated</td><td>{{ u.note ?? '' }}</td><td>{{ u.newValue }}</td> }
                  }
                </tr>
              } @empty {
                <tr><td colspan="6" class="table-empty">{{ page() ? 'No updates yet.' : 'Loading...' }}</td></tr>
              }
            </tbody>
          </table>
        </div>
        @if (page(); as p) {
          <app-pagination [page]="p.page" [totalPages]="p.totalPages" [totalCount]="p.totalCount" (pageChange)="load($event)" />
        }
      </div>
    </app-modal>
  `,
  styles: [`.su-comment { white-space: pre-wrap; overflow-wrap: anywhere; }`],
})
export class SaleUpdatesModal implements OnInit {
  readonly saleId = input.required<string>();
  /** "sale S-…" / "quotation QT-…", in the title. */
  readonly name = input('');
  readonly closed = output<void>();
  private readonly service = inject(QuotationsService);
  protected readonly when = formatDateTime;
  readonly page = signal<PagedResult<QuotationUpdate> | null>(null);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load(1);
  }

  async load(page: number): Promise<void> {
    this.error.set(null);
    try {
      this.page.set(await this.service.updates(this.saleId(), page, PAGE_SIZE));
    } catch (err) {
      this.error.set(errorText(err));
    }
  }
}
