import { Injectable, inject } from '@angular/core';
import type { PagedResult } from '../../shared/interfaces/api.interface';
import type { Sale, SaleQuery, SaleUpdate, SalesPage, SalesSummaryRow, SellerOption } from '../../shared/interfaces/sale.interface';
import { GlobalRestService, toQuery } from '../rest/global-rest-service';

/** /api/admin/sales — sales recorded in the User Panel (read-only): list, summary per person / manager, detail, CSV exports. */
@Injectable({ providedIn: 'root' })
export class SalesService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/admin/sales';

  list = (q: SaleQuery) => this.rest.get<SalesPage>(`${this.base}${toQuery(q)}`);
  get = (id: string) => this.rest.get<Sale>(`${this.base}/${id}`);
  /** The sale's log, newest first (quotation generated, tracking status changes, approved / rejected, comments). */
  updates = (id: string, page: number, pageSize: number) =>
    this.rest.get<PagedResult<SaleUpdate>>(`${this.base}/${id}/updates${toQuery({ page, pageSize })}`);
  summary = (q: { groupBy: 'seller' | 'manager'; soldFrom?: string; soldTo?: string }) =>
    this.rest.get<SalesSummaryRow[]>(`${this.base}/summary${toQuery(q)}`);
  sellers = () => this.rest.get<SellerOption[]>(`${this.base}/sellers`);
  /** The order form PDF the User Panel saved by order number: opened in a new tab (preview) or saved as {saleNumber}.pdf. */
  previewOrderPdf = (id: string) => this.rest.open(`${this.base}/${id}/order-form-pdf`);
  downloadOrderPdf = (id: string, saleNumber: string) => this.rest.download(`${this.base}/${id}/order-form-pdf?download=true`, `${saleNumber}.pdf`);
  /** Every sale matching the filters (no paging) as a CSV file; the server refuses more than 50,000. */
  exportList = (q: Omit<SaleQuery, 'page' | 'pageSize'>) => this.rest.download(`${this.base}/export${toQuery(q)}`, 'sales.csv');
  exportSummary = (q: { groupBy: 'seller' | 'manager'; soldFrom?: string; soldTo?: string }) =>
    this.rest.download(`${this.base}/summary/export${toQuery(q)}`, `sales-by-${q.groupBy === 'manager' ? 'manager' : 'person'}.csv`);
}
