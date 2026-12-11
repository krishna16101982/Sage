import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { RichTextView } from '../../../component/rich-text-view/rich-text-view';
import { AuthService } from '../../../services/auth/auth.service';
import { MessageService } from '../../../services/message/message.service';
import { errorText } from '../../../services/rest/global-rest-service';
import { SalesService } from '../../../services/sales/sales.service';
import { OrderFormService } from '../../../services/order-form/order-form.service';
import type { OrderDetails } from '../../../shared/interfaces/order-form.interface';
import { WORDING_SECTIONS } from '../../../shared/utils/order-wording';
import type { CancelRequest, Sale } from '../../../shared/interfaces/sale.interface';
import { formatDate } from '../../../shared/utils/dates';
import { formatDateTime, formatDuration, formatInr } from '../../../shared/utils/format';
import { CancelDecisionModal } from '../cancel-decision-modal/cancel-decision-modal.component';
import { SalesCancelModal } from './sales-cancel-modal/sales-cancel-modal.component';
import { QuotationPanel } from '../quotation-panel/quotation-panel.component';
import { SaleComments } from '../sale-comments/sale-comments.component';

/**
 * /sales/:id — one sale (own, or a team member's for a manager).
 * Cancelling: a sales manager cancels directly and approves or rejects requests from the team. A sales person sees
 * "Request cancellation" only when their manager allowed it; the sale is cancelled only when the manager approves.
 * A quotation (Generate Quote) shows its Quotation Status, log and comments; until it is approved it cannot be cancelled.
 */
@Component({
  selector: 'app-sales-view',
  imports: [RouterLink, Alert, SalesCancelModal, CancelDecisionModal, RichTextView, QuotationPanel, SaleComments],
  styles: [`
    .sv-page { max-width: 76rem; }
    .sv-layout { display: grid; grid-template-columns: minmax(0, 1fr) 22rem; gap: 1rem; align-items: start; }
    @media (max-width: 72rem) { .sv-layout { grid-template-columns: minmax(0, 1fr); } }
  `],
  templateUrl: './sales-view.component.html',
})
export class SalesView implements OnInit {
  /** From the route (:id). */
  readonly id = input.required<string>();
  private readonly service = inject(SalesService);
  private readonly auth = inject(AuthService);
  protected readonly inr = formatInr;
  protected readonly date = formatDate;
  protected readonly dateTime = formatDateTime;
  protected readonly durationText = formatDuration;

  readonly sale = signal<Sale | null>(null);
  /** Order-form details (GST, terms, contacts); hasOrderForm is false for a sale from the simple page. */
  readonly order = signal<OrderDetails | null>(null);
  private readonly orderFormService = inject(OrderFormService);
  protected readonly wordingSections = WORDING_SECTIONS;
  readonly wordingOpen = signal(false);
  /** Order form PDF: busy while it is fetched; its error shows on the card. */
  readonly pdfBusy = signal(false);
  readonly pdfError = signal<string | null>(null);

  /** The saved order as a Word file ({saleNumber}.docx). */
  async orderWord(): Promise<void> {
    const s = this.sale();
    if (!s) return;
    this.pdfError.set(null);
    this.pdfBusy.set(true);
    try {
      await this.orderFormService.downloadWord(s.id, s.saleNumber);
    } catch (err) {
      this.pdfError.set(errorText(err, 'The Word file could not be made.'));
    } finally {
      this.pdfBusy.set(false);
    }
  }

  /** Opens (preview) or saves (download) the order form PDF saved by order number. */
  async orderPdf(download: boolean): Promise<void> {
    const s = this.sale();
    if (!s) return;
    this.pdfError.set(null);
    this.pdfBusy.set(true);
    try {
      if (download) await this.orderFormService.downloadPdf(s.id, s.saleNumber);
      else await this.orderFormService.previewPdf(s.id);
    } catch (err) {
      this.pdfError.set(errorText(err, 'The order form PDF could not be opened.'));
    } finally {
      this.pdfBusy.set(false);
    }
  }
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(inject(MessageService).take());
  /** Which dialog is open. */
  readonly dialog = signal<'cancel' | 'request' | null>(null);
  readonly deciding = signal<{ request: CancelRequest; approve: boolean } | null>(null);

  readonly isMine = computed(() => this.sale()?.sellerId === this.auth.user()?.id);
  /** A quotation that is not approved yet (Pending or Rejected): not an order. */
  readonly isOpenQuote = computed(() => this.sale()?.quoteStatus === 'Pending' || this.sale()?.quoteStatus === 'Rejected');
  /** A manager looking at a team member's sale goes back to Team sales (quotations: to the quotations list). */
  readonly backLink = computed(() =>
    this.isOpenQuote()
      ? (this.sale() && !this.isMine() ? '/sales/team-quotations' : '/sales/quotations')
      : (this.sale() && !this.isMine() ? '/sales/team' : '/sales/list'));
  readonly pendingRequest = computed(() => this.sale()?.cancelRequests?.find((r) => r.status === 'Pending') ?? null);
  readonly latestRequest = computed(() => this.sale()?.cancelRequests?.[0] ?? null);

  /** Sales managers cancel directly (their own sales and their team's). */
  readonly canCancel = computed(() => this.sale()?.status === 'Active' && !this.isOpenQuote() && !!this.auth.user()?.isManager);
  /** A sales person their manager allowed, for their own active sale with no request waiting. */
  readonly canRequest = computed(
    () => this.sale()?.status === 'Active' && !this.isOpenQuote() && this.isMine() && !!this.auth.user()?.canRequestCancellation && !this.pendingRequest(),
  );
  /** The manager of the seller decides a waiting request. */
  readonly canDecide = computed(() => !!this.pendingRequest() && !!this.auth.user()?.isManager && !this.isMine());

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  private async load(): Promise<void> {
    try {
      this.sale.set(await this.service.get(this.id()));
      this.orderFormService.details(this.id()).then((d) => this.order.set(d), () => this.order.set(null));
    } catch (err) {
      this.error.set(errorText(err, 'Sale not found.'));
    }
  }

  /** Approved / rejected on the quotation card. */
  /** Bumped when the log changed here (approved / rejected): the Comments and UPDATES cards load again. */
  readonly logVersion = signal(0);

  async quoteDecided(e: { sale: Sale; message: string }): Promise<void> {
    this.notice.set(e.message);
    await this.load();
    this.logVersion.update((v) => v + 1);
  }

  async finished(message: string): Promise<void> {
    this.dialog.set(null);
    this.deciding.set(null);
    this.notice.set(message);
    await this.load();
  }
}
