import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { Pagination } from '../../../component/pagination/pagination';
import { SortHeader } from '../../../component/sort-header/sort-header';
import { LeadsService } from '../../../services/leads/leads.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { AdminLead, AdminLeadOptions, AdminLeadQuery, AdminLeadsPage } from '../../../shared/interfaces/lead.interface';
import { formatDate } from '../../../shared/utils/dates';
import { formatInr } from '../../../shared/utils/format';
import { SalesTabs } from '../sales-tabs/sales-tabs.component';

type SortKey = NonNullable<AdminLeadQuery['sortBy']>;

/**
 * /sales/leads — every sales user's leads (the User Panel's Lead Records), read-only. Paging, filters and sorting happen in
 * the database (dbo.usp_Lead_GetPaged); the order made from a lead links to the sale.
 */
@Component({
  selector: 'app-leads-list',
  imports: [FormsModule, RouterLink, Alert, Pagination, SortHeader, SalesTabs],
  templateUrl: './leads-list.component.html',
})
export class LeadsList implements OnInit, OnDestroy {
  private readonly service = inject(LeadsService);
  protected readonly inr = formatInr;
  protected readonly date = formatDate;

  search = '';
  statusId = '';
  productId = '';
  assignedId = '';
  generatedById = '';
  from = '';
  to = '';
  page = 1;
  private searchTimer: ReturnType<typeof setTimeout> | undefined;

  readonly sortBy = signal<SortKey>('leadNumber');
  readonly sortDirection = signal<'asc' | 'desc'>('desc');
  readonly options = signal<AdminLeadOptions>({ statuses: [], products: [], salesUsers: [] });
  readonly data = signal<AdminLeadsPage | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.service.options().then(
      (o) => this.options.set(o),
      (err) => this.error.set(errorText(err, 'Unable to load the filters.')),
    );
    this.load();
  }

  ngOnDestroy(): void {
    clearTimeout(this.searchTimer);
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.data.set(
        await this.service.list({
          search: this.search.trim() || undefined,
          statusId: this.statusId || undefined,
          productId: this.productId || undefined,
          assignedId: this.assignedId || undefined,
          generatedById: this.generatedById || undefined,
          from: this.from || undefined,
          to: this.to || undefined,
          sortBy: this.sortBy(),
          sortDirection: this.sortDirection(),
          page: this.page,
          pageSize: 20,
        }),
      );
    } catch (err) {
      this.error.set(errorText(err, 'Unable to load leads.'));
    } finally {
      this.loading.set(false);
    }
  }

  /** A filter changed: back to page 1 (typing in the search box waits a moment). */
  changed(typing = false): void {
    clearTimeout(this.searchTimer);
    if (typing) {
      this.searchTimer = setTimeout(() => this.changed(), 350);
      return;
    }
    this.page = 1;
    this.load();
  }

  clear(): void {
    this.search = this.statusId = this.productId = this.assignedId = this.generatedById = this.from = this.to = '';
    this.changed();
  }

  get filtered(): boolean {
    return !!(this.search || this.statusId || this.productId || this.assignedId || this.generatedById || this.from || this.to);
  }

  sort(key: SortKey, direction: 'asc' | 'desc'): void {
    this.sortBy.set(key);
    this.sortDirection.set(direction);
    this.page = 1;
    this.load();
  }

  goTo(page: number): void {
    this.page = page;
    this.load();
  }

  /** "Order 000070" from the sale number S-2026-000070. */
  orderNo(l: AdminLead): string {
    const n = l.saleNumber ?? '';
    return 'Order ' + (n.split('-').pop() ?? n);
  }

  statusClass(code: string): string {
    switch (code) {
      case 'WON': return 'badge badge-success';
      case 'LOST':
      case 'DISQUALIFIED': return 'badge badge-danger';
      case 'HOLD':
      case 'PROPOSAL': return 'badge badge-warning';
      default: return 'badge';
    }
  }
}
