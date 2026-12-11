import { Component, effect, inject, input, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Alert } from '../../../component/alert/alert';
import { QuotationsService } from '../../../services/quotations/quotations.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { QuotationUpdate } from '../../../shared/interfaces/sale.interface';
import { formatDateTime } from '../../../shared/utils/format';
import { SaleUpdatesModal } from './sale-updates-modal.component';

/** How many comments and updates the right-hand cards show; View All Updates pages through the rest. */
const RECENT = 5;

/**
 * Right-hand column of /sales/:id, laid out like Lead Records > Edit lead: Comments (write one, POST, the latest five) and
 * UPDATES (the latest five of the log: generated, tracking-free status decisions and comments), with View All Updates
 * opening every update and comment a page at a time (dbo.usp_QuotationUpdate_GetPaged). For quotations and for orders saved
 * with the order form.
 */
@Component({
  selector: 'app-sale-comments',
  imports: [FormsModule, Alert, SaleUpdatesModal],
  template: `
    <div class="stack">
      <section class="card">
        <div class="card-body stack-sm">
          <h2 class="section-title">Comments</h2>
          <textarea class="field" rows="3" maxlength="2000" aria-label="Comment" placeholder="Write a comment"
                    [ngModel]="commentText()" (ngModelChange)="commentText.set($event)"></textarea>
          @if (commentError()) { <app-alert kind="error">{{ commentError() }}</app-alert> }
          <div><button type="button" class="btn btn-primary" [disabled]="commentBusy()" (click)="postComment()">{{ commentBusy() ? 'Posting...' : 'POST' }}</button></div>
          <ul class="sc-feed">
            @for (c of comments(); track c.id) {
              <li>
                <div class="sc-comment">{{ c.newValue }}</div>
                <div class="sc-meta">{{ c.byName }} · {{ when(c.createdAtUtc) }}</div>
              </li>
            } @empty {
              <li class="text-muted">No Comment Yet</li>
            }
          </ul>
        </div>
      </section>

      <section class="card">
        <div class="card-body stack-sm">
          <h2 class="section-title">UPDATES</h2>
          @if (error()) { <app-alert kind="error">{{ error() }}</app-alert> }
          <ul class="sc-feed">
            @for (u of recent(); track u.id) {
              <li>
                <div class="sc-value">{{ describe(u) }}</div>
                <div class="sc-meta">{{ u.byName }} · {{ when(u.createdAtUtc) }}</div>
              </li>
            } @empty {
              <li class="text-muted">No updates yet</li>
            }
          </ul>
          <div><button type="button" class="btn btn-secondary" (click)="openUpdates()">View All Updates ({{ updatesTotal() }})</button></div>
        </div>
      </section>
    </div>

    @if (showUpdates()) {
      <app-sale-updates-modal [saleId]="saleId()" [name]="name()" (closed)="showUpdates.set(false)" />
    }
  `,
  styles: [`
    .sc-feed { list-style: none; margin: 0; padding: 0; }
    .sc-feed > li { padding: 0.625rem 0; font-size: 0.875rem; }
    .sc-feed > li + li { border-top: 1px solid var(--color-border); }
    .sc-meta { font-size: 0.75rem; color: var(--color-text-muted); }
    .sc-comment { white-space: pre-wrap; overflow-wrap: anywhere; }
    .sc-value { overflow-wrap: anywhere; }
  `],
})
export class SaleComments {
  readonly saleId = input.required<string>();
  /** "Quotation QT-…" / "Sale S-…", in the All updates title. */
  readonly name = input('');
  /** Bumped by the page when something it did changed the log (e.g. the quotation was approved): the cards load again. */
  readonly refresh = input(0);
  private readonly service = inject(QuotationsService);
  protected readonly when = formatDateTime;

  readonly comments = signal<QuotationUpdate[]>([]);
  readonly recent = signal<QuotationUpdate[]>([]);
  readonly updatesTotal = signal(0);
  readonly error = signal<string | null>(null);
  readonly commentText = signal('');
  readonly commentBusy = signal(false);
  readonly commentError = signal<string | null>(null);
  readonly showUpdates = signal(false);

  constructor() {
    effect(() => {
      this.saleId();
      this.refresh();
      untracked(() => this.load());
    });
  }

  async load(): Promise<void> {
    const id = this.saleId();
    this.error.set(null);
    try {
      const [comments, updates] = await Promise.all([this.service.updates(id, 1, RECENT, 'Comment'), this.service.updates(id, 1, RECENT)]);
      this.comments.set(comments.items);
      this.recent.set(updates.items);
      this.updatesTotal.set(updates.totalCount);
    } catch (err) {
      this.error.set(errorText(err, 'Unable to load the comments and updates.'));
    }
  }

  async postComment(): Promise<void> {
    const text = this.commentText().trim();
    if (!text) {
      this.commentError.set('Write a comment.');
      return;
    }
    this.commentError.set(null);
    this.commentBusy.set(true);
    try {
      await this.service.addComment(this.saleId(), text);
      this.commentText.set('');
      await this.load();
    } catch (err) {
      this.commentError.set(errorText(err));
    } finally {
      this.commentBusy.set(false);
    }
  }

  openUpdates(): void {
    this.showUpdates.set(true);
  }

  /** One update as people read it (as on the lead page). */
  describe(u: QuotationUpdate): string {
    switch (u.kind) {
      case 'Created': return `Quotation ${u.newValue ?? ''} generated${u.note ? ` (${u.note})` : ''}`;
      case 'Status': return `Quotation status: ${u.oldValue ?? 'Pending'} → ${u.newValue ?? ''}${u.note ? ` (order ${u.note})` : ''}`;
      case 'Comment': return `Comment: ${u.newValue ?? ''}`;
      case 'Tracking': return `Tracking status: ${u.oldValue ?? '(none)'} → ${u.newValue ?? ''}`;
      default: return u.newValue ?? '';
    }
  }
}
