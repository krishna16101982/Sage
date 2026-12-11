import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { Modal } from '../../../component/modal/modal';
import { MessageService } from '../../../services/message/message.service';
import { Pagination } from '../../../component/pagination/pagination';
import { LeadsService } from '../../../services/leads/leads.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { PagedResult } from '../../../shared/interfaces/api.interface';
import type { Lead, LeadOptions } from '../../../shared/interfaces/lead.interface';

/** Filters of the list (sent to the API; the database pages and filters). */
interface LeadFilters {
  search: string;
  statusId: number | null;
  assignedId: string | null;
  productId: number | null;
  from: string;
  to: string;
}

const PAGE_SIZE = 25;

/**
 * /leads — Lead Records. A sales user sees their own leads (created, generated or assigned), a manager also their team's. Filters, sorting and paging happen in the database
 * (dbo.usp_Lead_GetPaged); the page only shows one page at a time. New Lead opens /leads/new; View / Edit open the lead's
 * details page /leads/:id (editable for the creator and their manager). Generate Quote (Proposal leads with no order and no quotation waiting: opens the order form as a quotation) and
 * Delete (managers).
 */
@Component({
  selector: 'app-leads-list',
  imports: [FormsModule, RouterLink, Alert, Modal, Pagination],
  templateUrl: './leads-list.component.html',
  styles: [`
    .lead-filters { display: flex; flex-wrap: wrap; gap: 0.5rem; align-items: center; }
    .lead-filters .field { width: auto; min-width: 9rem; }
    .lead-filters .lead-search { min-width: 16rem; flex: 1 1 16rem; }
    .pill { display: inline-flex; align-items: center; gap: 0.3rem; padding: 0.1rem 0.5rem; border-radius: 999px; font-size: 0.75rem; font-weight: 500; white-space: nowrap; }
    .pill::before { content: ''; width: 0.4rem; height: 0.4rem; border-radius: 50%; background: currentColor; }
    .pill-OPEN { background: #eef2ff; color: #4f46e5; }
    .pill-WARM { background: #fef3c7; color: #b45309; }
    .pill-DEMO { background: #ecfeff; color: #0e7490; }
    .pill-POC { background: #fdf4ff; color: #a21caf; }
    .pill-PROPOSAL { background: #fff7ed; color: #c2410c; }
    .pill-WON { background: #ecfdf5; color: #047857; }
    .pill-LOST { background: #fef2f2; color: #dc2626; }
    .pill-HOLD { background: #f1f5f9; color: #475569; }
    .pill-DISQUALIFIED { background: #f1f5f9; color: #334155; }
    .lead-actions { display: flex; gap: 0.75rem; white-space: nowrap; }
  `],
})
export class LeadsList implements OnInit, OnDestroy {
  private readonly service = inject(LeadsService);
  private readonly router = inject(Router);
  private readonly messages = inject(MessageService);

  readonly options = signal<LeadOptions | null>(null);
  readonly data = signal<PagedResult<Lead> | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  filters: LeadFilters = { search: '', statusId: null, assignedId: null, productId: null, from: '', to: '' };
  page = 1;
  private searchTimer: ReturnType<typeof setTimeout> | undefined;

  readonly deleting = signal<Lead | null>(null);
  readonly deleteBusy = signal(false);
  readonly deleteError = signal<string | null>(null);

  /** Everyone who may appear on a lead (inactive people stay in the filters). */
  readonly people = computed(() => this.options()?.salesUsers ?? []);

  async ngOnInit(): Promise<void> {
    this.notice.set(this.messages.take());
    this.service.options().then((o) => this.options.set(o), (err) => this.error.set(errorText(err, 'Unable to load the lead lists.')));
    await this.load();
  }

  ngOnDestroy(): void {
    clearTimeout(this.searchTimer);
  }

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    const f = this.filters;
    try {
      this.data.set(await this.service.list({
        search: f.search.trim() || undefined,
        statusId: f.statusId ?? undefined,
        assignedId: f.assignedId ?? undefined,
        productId: f.productId ?? undefined,
        from: f.from || undefined,
        to: f.to || undefined,
        page: this.page,
        pageSize: PAGE_SIZE,
      }));
    } catch (err) {
      this.error.set(errorText(err, 'Unable to load leads.'));
    } finally {
      this.loading.set(false);
    }
  }

  /** Any filter changed: back to page 1 (typing in search waits a moment). */
  filterChanged(debounce = false): void {
    clearTimeout(this.searchTimer);
    const run = () => { this.page = 1; this.load(); };
    if (debounce) this.searchTimer = setTimeout(run, 300); else run();
  }

  goTo(page: number): void {
    this.page = page;
    this.load();
  }

  /** Row number across pages. */
  rowNumber(index: number): number {
    return ((this.data()?.page ?? 1) - 1) * (this.data()?.pageSize ?? PAGE_SIZE) + index + 1;
  }

  /** "S-2026-000070" -> "000070": the order's running number, without the prefix and year. */
  orderNo(saleNumber: string): string {
    return saleNumber.split('-').pop() || saleNumber;
  }

  generateQuote(lead: Lead): void {
    this.router.navigate(['/sales/order-form'], { queryParams: { leadId: lead.id, quote: 1 } });
  }

  async confirmDelete(): Promise<void> {
    const lead = this.deleting();
    if (!lead) return;
    this.deleteBusy.set(true);
    this.deleteError.set(null);
    try {
      await this.service.remove(lead.id);
      this.deleting.set(null);
      this.notice.set(`Lead ${lead.leadNumber} deleted.`);
      await this.load();
    } catch (err) {
      this.deleteError.set(errorText(err));
    } finally {
      this.deleteBusy.set(false);
    }
  }
}
