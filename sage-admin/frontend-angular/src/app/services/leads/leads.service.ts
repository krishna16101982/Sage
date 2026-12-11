import { Injectable, inject } from '@angular/core';
import type { AdminLeadOptions, AdminLeadQuery, AdminLeadsPage } from '../../shared/interfaces/lead.interface';
import type { LeadSummary } from '../../shared/interfaces/lead-summary.interface';
import { GlobalRestService, toQuery } from '../rest/global-rest-service';

/** /api/admin/leads — the User Panel's leads as the Admin Panel sees them (Sales.View): dashboard figures and the read-only list. */
@Injectable({ providedIn: 'root' })
export class LeadsService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/admin/leads';

  /** Dashboard figures: every lead, or one sales user's (salesUserId = their id). */
  summary = (salesUserId?: string) => this.rest.get<LeadSummary>(`${this.base}/summary${toQuery({ salesUserId })}`);

  /** Every sales user's leads, one page (paged and filtered by the database). */
  list = (q: AdminLeadQuery) => this.rest.get<AdminLeadsPage>(`${this.base}${toQuery(q)}`);

  /** Statuses, products and sales users for the filters. */
  options = () => this.rest.get<AdminLeadOptions>(`${this.base}/options`);
}
