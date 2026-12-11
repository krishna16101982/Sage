import { Injectable, inject } from '@angular/core';
import type { PagedResult } from '../../shared/interfaces/api.interface';
import type { QuotationUpdate, Sale } from '../../shared/interfaces/sale.interface';
import { GlobalRestService, toQuery } from '../rest/global-rest-service';

/**
 * /api/user/quotations — a quotation's Quotation Status (Approved / Rejected), its log and comments. Quotations are listed
 * with SalesService.list({ quotes: true }) and saved with the order form (asQuotation).
 */
@Injectable({ providedIn: 'root' })
export class QuotationsService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/user/quotations';

  /** Approved: it becomes an order (order number, Order forms) and its lead is Won. Rejected: kept as a record. */
  setStatus = (id: string, status: 'Approved' | 'Rejected', comment?: string) =>
    this.rest.put<Sale>(`${this.base}/${id}/status`, { status, comment: comment || undefined });
  /** The log (generated, approved / rejected) and comments, newest first; kind 'Comment' = comments only. */
  updates = (id: string, page = 1, pageSize = 10, kind?: 'Comment') =>
    this.rest.get<PagedResult<QuotationUpdate>>(`${this.base}/${id}/updates${toQuery({ kind, page, pageSize })}`);
  addComment = (id: string, comment: string) => this.rest.post<QuotationUpdate>(`${this.base}/${id}/comments`, { comment });
}
