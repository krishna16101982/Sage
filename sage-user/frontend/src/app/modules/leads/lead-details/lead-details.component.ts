import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { ComboBox, type ComboOption } from '../../../component/combo-box/combo-box';
import { Modal } from '../../../component/modal/modal';
import { type MultiOption } from '../../../component/multi-select/multi-select';
import { PageHeader } from '../../../component/page-header/page-header';
import { Pagination } from '../../../component/pagination/pagination';
import { LeadsService } from '../../../services/leads/leads.service';
import { MessageService } from '../../../services/message/message.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { PagedResult } from '../../../shared/interfaces/api.interface';
import type { Lead, LeadComment, LeadOptions, LeadUpdate } from '../../../shared/interfaces/lead.interface';
import { formatDateTime } from '../../../shared/utils/format';
import { LeadPlaces } from '../lead-places';
import { FOLLOW_UP_TIMES, JUNK_STATUSES, LEAD_FORM_STYLES, type LeadForm, blankLeadForm, categoryOfProduct, formatProblems, leadFormOf, leadInputOf, listWith, productsOfCategory } from '../lead-form';

/** The fields of Lead Information that have their own Update button, and the form fields each one saves. */
type UpdateField = 'assignedId' | 'status' | 'productIds' | 'nextFollowUpDate' | 'followUpTime' | 'closingDate' | 'monthlyExpectedRevenue' | 'website';
const FIELD_KEYS: Record<UpdateField, (keyof LeadForm)[]> = {
  assignedId: ['assignedId'], status: ['statusId', 'statusReason'], productIds: ['productIds'], nextFollowUpDate: ['nextFollowUpDate'],
  followUpTime: ['followUpTime'], closingDate: ['closingDate'], monthlyExpectedRevenue: ['monthlyExpectedRevenue'], website: ['website'],
};
const FIELD_LABELS: Record<UpdateField, string> = {
  assignedId: 'Assign to', status: 'Lead status', productIds: 'Product', nextFollowUpDate: 'Follow up date', followUpTime: 'Follow up time',
  closingDate: 'Expected closer date', monthlyExpectedRevenue: 'Tentative cost', website: 'Web site',
};
const COMMENTS_PAGE = 10;
const UPDATES_PAGE = 20;

/**
 * /leads/:id — Details of Lead No. (LD-0001). Everyone sees every lead; the creator and their manager change it: each
 * field of Lead Information has its own Update button (it saves that field only), and Save saves the whole form.
 * Right side: Comments (every sales user can post) and the latest updates, with View All Updates (every change, comment
 * and order, row by row, paged by the database). Generate Quote (Proposal leads) opens the order form as a quotation for this lead.
 */
@Component({
  selector: 'app-lead-details',
  imports: [FormsModule, RouterLink, Alert, ComboBox, Modal, PageHeader, Pagination],
  templateUrl: './lead-details.component.html',
  styles: [LEAD_FORM_STYLES, `
    .ld-layout { display: grid; grid-template-columns: minmax(0, 1fr) 22rem; gap: 1rem; align-items: start; }
    @media (max-width: 72rem) { .ld-layout { grid-template-columns: minmax(0, 1fr); } }
    .ld-meta { font-size: 0.8125rem; color: var(--color-text-muted); }
    .ld-feed { list-style: none; margin: 0; padding: 0; }
    .ld-feed > li { padding: 0.625rem 0; font-size: 0.875rem; }
    .ld-feed > li + li { border-top: 1px solid var(--color-border); }
    .ld-feed-meta { font-size: 0.75rem; color: var(--color-text-muted); }
    .ld-comment { white-space: pre-wrap; overflow-wrap: anywhere; }
    .ld-value { overflow-wrap: anywhere; }
  `],
})
export class LeadDetails implements OnInit {
  /** From the route (:id). */
  readonly id = input.required<string>();
  private readonly service = inject(LeadsService);
  private readonly messages = inject(MessageService);
  private readonly router = inject(Router);
  protected readonly when = formatDateTime;
  protected readonly times = FOLLOW_UP_TIMES;
  protected readonly labels = FIELD_LABELS;

  readonly lead = signal<Lead | null>(null);
  readonly options = signal<LeadOptions | null>(null);
  readonly form = signal<LeadForm>(blankLeadForm());
  /** State and City from i2k2's lists when signed in through i2k2 (as on Add company). */
  readonly places = new LeadPlaces();
  readonly loadError = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  /** What is being saved: a field, 'all', or null. */
  readonly saving = signal<UpdateField | 'all' | null>(null);
  readonly submitted = signal(false);

  readonly canEdit = computed(() => this.lead()?.canEdit ?? false);
  readonly isJunk = computed(() => JUNK_STATUSES.includes(this.options()?.statuses.find((s) => s.id === this.form().statusId)?.code ?? ''));
  /** Active sales users, plus the lead's assigned person if switched off since. */
  readonly people = computed<ComboOption[]>(() => (this.options()?.salesUsers ?? [])
    .filter((u) => u.isActive || u.id === this.lead()?.assignedId)
    .map((u) => ({ id: u.id, label: u.name, hint: [u.role === 'SalesManager' ? 'Manager' : '', u.isActive ? '' : 'inactive'].filter(Boolean).join(', ') || undefined })));
  /** Category chosen on the page (undefined = none chosen yet: the product's own category is shown). */
  private readonly categoryChoice = signal<number | null | undefined>(undefined);
  /** The Category drop-down: filters the Product drop-down. Not saved; it follows the chosen product. */
  readonly categoryId = computed(() => {
    const chosen = this.categoryChoice();
    return chosen !== undefined ? chosen : categoryOfProduct(this.options()?.products ?? [], this.form().productIds[0]);
  });

  /** A category chosen: a product of another category is cleared. */
  chooseCategory(id: number | null): void {
    this.categoryChoice.set(id);
    const productCategory = categoryOfProduct(this.options()?.products ?? [], this.form().productIds[0]);
    if (id != null && productCategory != null && productCategory !== id) this.set('productIds', []);
  }
  readonly products = computed<MultiOption[]>(() =>
    productsOfCategory(listWith(this.options()?.products ?? [], this.lead()?.productIds ?? [], this.lead()?.productNames), this.categoryId())
      .map((p) => ({ id: p.id, label: p.name })));
  readonly sources = computed(() => listWith(this.options()?.sources ?? [], [this.lead()?.sourceId], this.lead()?.sourceName));

  /** Save (the whole form): the required fields of the old portal's lead page and the formats. */
  readonly problems = computed(() => {
    const f = this.form();
    const missing = [
      [f.clientName, 'client name'], [f.clientEmail, 'email address'], [f.clientPhone, 'phone number'], [f.statusId, 'lead status'],
      [f.productIds.length ? 'x' : '', 'product'], [f.closingDate, 'expected closer date'],
    ].filter(([v]) => v === null || String(v).trim() === '').map(([, label]) => label as string);
    return [...(missing.length ? [`Fill in: ${missing.join(', ')}.`] : []), ...formatProblems(f)];
  });

  // Comments
  readonly comments = signal<LeadComment[]>([]);
  readonly commentsTotal = signal(0);
  private commentsPage = 0;
  readonly commentText = signal('');
  readonly commentBusy = signal(false);
  readonly commentError = signal<string | null>(null);

  // Updates
  readonly recent = signal<LeadUpdate[]>([]);
  readonly updatesTotal = signal(0);
  readonly allUpdates = signal<PagedResult<LeadUpdate> | null>(null);
  readonly showUpdates = signal(false);
  readonly updatesError = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    this.notice.set(this.messages.take());
    this.service.options().then((o) => this.options.set(o), (err) => this.error.set(errorText(err, 'Unable to load the lead lists.')));
    try {
      const lead = await this.service.get(this.id());
      this.lead.set(lead);
      this.form.set(leadFormOf(lead));
      void this.places.load(lead.clientState ?? '');
    } catch (err) {
      this.loadError.set(errorText(err, 'Lead not found.'));
      return;
    }
    this.moreComments();
    this.loadRecent();
  }

  set<K extends keyof LeadForm>(field: K, value: LeadForm[K]): void {
    this.form.update((f) => ({ ...f, [field]: value }));
  }

  /** A state from i2k2's list: the city is chosen again, from that state's cities. */
  chooseState(name: string): void {
    this.form.update((f) => ({ ...f, clientState: name, clientCity: '' }));
    void this.places.stateChosen(name);
  }

  /** The field differs from the saved lead (its Update button is on). */
  changed(field: UpdateField): boolean {
    const lead = this.lead();
    if (!lead) return false;
    const saved = leadFormOf(lead), f = this.form();
    return FIELD_KEYS[field].some((k) => JSON.stringify(normal(f[k])) !== JSON.stringify(normal(saved[k])));
  }

  /** One Update button: the lead as saved, with only this field changed. */
  async updateField(field: UpdateField): Promise<void> {
    const lead = this.lead();
    if (!lead || !this.canEdit()) return;
    const next = leadFormOf(lead), f = this.form();
    for (const k of FIELD_KEYS[field]) (next as unknown as Record<string, unknown>)[k] = f[k];
    const missing = (field === 'status' && !next.statusId) || (field === 'productIds' && next.productIds.length === 0) || (field === 'closingDate' && !next.closingDate);
    const problems = missing ? [`Fill in the ${FIELD_LABELS[field].toLowerCase()}.`] : formatProblems(next).filter((p) => !formatProblems(leadFormOf(lead)).includes(p));
    if (problems.length) { this.error.set(problems.join(' ')); return; }
    const saved = await this.save(next, field);
    if (saved) {
      // Only this field takes the saved value; other edits on the form stay as they are.
      const fresh = leadFormOf(saved);
      this.form.update((cur) => {
        const copy = { ...cur } as unknown as Record<string, unknown>;
        for (const k of FIELD_KEYS[field]) copy[k] = fresh[k];
        return copy as unknown as LeadForm;
      });
      this.notice.set(`${FIELD_LABELS[field]} updated.`);
    }
  }

  /** Save: the whole form. */
  async saveAll(): Promise<void> {
    this.submitted.set(true);
    if (!this.canEdit() || this.problems().length > 0) return;
    const saved = await this.save(this.form(), 'all');
    if (saved) {
      this.form.set(leadFormOf(saved));
      this.submitted.set(false);
      this.notice.set(`Lead ${saved.leadNumber} saved.`);
    }
  }

  private async save(f: LeadForm, what: UpdateField | 'all'): Promise<Lead | null> {
    const lead = this.lead()!;
    const junk = JUNK_STATUSES.includes(this.options()?.statuses.find((s) => s.id === f.statusId)?.code ?? '');
    this.error.set(null);
    this.notice.set(null);
    this.saving.set(what);
    try {
      const saved = await this.service.update(lead.id, leadInputOf(f, lead.companyId, junk));
      this.lead.set(saved);
      this.loadRecent();
      return saved;
    } catch (err) {
      this.error.set(errorText(err));
      return null;
    } finally {
      this.saving.set(null);
    }
  }

  generateQuote(): void {
    this.router.navigate(['/sales/order-form'], { queryParams: { leadId: this.lead()!.id, quote: 1 } });
  }

  // ---- Comments ----

  async moreComments(): Promise<void> {
    try {
      const page = await this.service.comments(this.id(), this.commentsPage + 1, COMMENTS_PAGE);
      this.commentsPage = page.page;
      this.comments.update((list) => [...list, ...page.items.filter((c) => !list.some((x) => x.id === c.id))]);
      this.commentsTotal.set(page.totalCount);
    } catch (err) {
      this.commentError.set(errorText(err, 'Unable to load the comments.'));
    }
  }

  async postComment(): Promise<void> {
    const text = this.commentText().trim();
    if (!text) { this.commentError.set('Write a comment.'); return; }
    this.commentBusy.set(true);
    this.commentError.set(null);
    try {
      const c = await this.service.addComment(this.id(), text);
      this.comments.update((list) => [c, ...list]);
      this.commentsTotal.update((n) => n + 1);
      this.commentText.set('');
      this.loadRecent();
    } catch (err) {
      this.commentError.set(errorText(err));
    } finally {
      this.commentBusy.set(false);
    }
  }

  // ---- Updates ----

  private async loadRecent(): Promise<void> {
    try {
      const page = await this.service.updates(this.id(), 1, 5);
      this.recent.set(page.items);
      this.updatesTotal.set(page.totalCount);
    } catch (err) {
      this.updatesError.set(errorText(err, 'Unable to load the updates.'));
    }
  }

  async openUpdates(page = 1): Promise<void> {
    this.showUpdates.set(true);
    this.updatesError.set(null);
    try {
      this.allUpdates.set(await this.service.updates(this.id(), page, UPDATES_PAGE));
    } catch (err) {
      this.updatesError.set(errorText(err, 'Unable to load the updates.'));
    }
  }

  /** One update as a sentence. */
  describe(u: LeadUpdate): string {
    switch (u.kind) {
      case 'Created': return `Lead ${u.newValue ?? ''} added`;
      case 'Comment': return `Comment: ${u.newValue ?? ''}`;
      case 'Order': return `Order ${u.newValue ?? ''} made from this lead`;
      case 'Quote': return `Quotation ${u.newValue ?? ''} ${u.field === 'Generated' ? 'generated' : (u.field ?? '').toLowerCase()}`;
      default: return `${u.field}: ${u.oldValue ?? '(empty)'} → ${u.newValue ?? '(empty)'}`;
    }
  }
}

/** Empty text, null and '' are the same; numbers typed as text compare as numbers. */
function normal(v: unknown): unknown {
  if (v === null || v === undefined || v === '') return null;
  if (typeof v === 'string') return v.trim() === '' ? null : (isNaN(Number(v)) ? v.trim() : Number(v));
  return v;
}
