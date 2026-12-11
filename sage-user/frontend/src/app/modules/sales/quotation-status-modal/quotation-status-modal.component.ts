import { Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Alert } from '../../../component/alert/alert';
import { Modal } from '../../../component/modal/modal';
import { QuotationsService } from '../../../services/quotations/quotations.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { Sale } from '../../../shared/interfaces/sale.interface';

/**
 * Quotation Status changed to Approved or Rejected: confirms it, with an optional comment. Approved makes the quotation an
 * order (order number, Order forms) and its lead Won; either way it is decided once. Emits the updated sale.
 */
@Component({
  selector: 'app-quotation-status-modal',
  imports: [FormsModule, Alert, Modal],
  templateUrl: './quotation-status-modal.component.html',
})
export class QuotationStatusModal {
  readonly sale = input.required<Sale>();
  readonly status = input.required<'Approved' | 'Rejected'>();
  readonly closed = output<void>();
  readonly done = output<{ sale: Sale; message: string }>();
  private readonly service = inject(QuotationsService);
  comment = '';
  readonly error = signal<string | null>(null);
  readonly busy = signal(false);

  async submit(): Promise<void> {
    this.error.set(null);
    this.busy.set(true);
    try {
      const sale = await this.service.setStatus(this.sale().id, this.status(), this.comment.trim());
      const message = this.status() === 'Approved'
        ? `Quotation ${sale.quoteNumber} approved. It is now order ${sale.saleNumber} in Order forms.`
        : `Quotation ${sale.quoteNumber} rejected.`;
      this.done.emit({ sale, message });
    } catch (err) {
      this.error.set(errorText(err));
    } finally {
      this.busy.set(false);
    }
  }
}
