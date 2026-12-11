import { Component, computed, input, output, signal } from '@angular/core';
import { Alert } from '../../../component/alert/alert';
import { TRACKING_SIGNED } from '../../../shared/interfaces/order-form.interface';
import type { Sale } from '../../../shared/interfaces/sale.interface';
import { formatDateTime } from '../../../shared/utils/format';
import { QuotationStatusModal } from '../quotation-status-modal/quotation-status-modal.component';

/**
 * The quotation card of /sales/:id (a sale made with Lead Records > Generate Quote): the Quotation Status box (Pending ->
 * Approved / Rejected, once, confirmed with an optional comment) and who decided and when. Comments and updates are in the
 * right-hand column (SaleComments).
 */
@Component({
  selector: 'app-quotation-panel',
  imports: [Alert, QuotationStatusModal],
  templateUrl: './quotation-panel.component.html',
  styles: [`
    .qp-status { border: 0; border-radius: 999px; padding: 0.2rem 0.7rem; font-size: 0.8125rem; font-weight: 500; }
    .quote-Pending { background: #fef3c7; color: #b45309; }
    .quote-Approved { background: #dcfce7; color: #15803d; }
    .quote-Rejected { background: #fee2e2; color: #b91c1c; }
  `],
})
export class QuotationPanel {
  readonly sale = input.required<Sale>();
  /** Approve needs the document Signed (tracking status). */
  readonly signed = computed(() => this.sale().trackingStatusId === TRACKING_SIGNED);
  /** The quotation was approved or rejected: the updated sale and the message to show. */
  readonly changed = output<{ sale: Sale; message: string }>();
  protected readonly when = formatDateTime;

  readonly deciding = signal<'Approved' | 'Rejected' | null>(null);
  readonly error = signal<string | null>(null);

  /** Approve / Reject radio: asks to confirm (with an optional comment); the radio goes back to Pending until then. */
  choose(status: 'Approved' | 'Rejected', radio: HTMLInputElement): void {
    const pending = radio.closest('.qd-choices')?.querySelector<HTMLInputElement>('input[value="Pending"]');
    if (pending) pending.checked = true;
    this.deciding.set(status);
  }

  decided(e: { sale: Sale; message: string }): void {
    this.deciding.set(null);
    this.changed.emit(e);
  }
}
