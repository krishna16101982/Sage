import type { PagedResult } from './api.interface';

/** One row of Admin Panel > Sales > Leads (mirrors SageAdminApi.Models.AdminLeadDto). Read-only. */
export interface AdminLead {
  id: string;
  leadNumber: string;
  companyId: string;
  companyName: string;
  clientName: string | null;
  clientEmail: string | null;
  clientPhone: string | null;
  productNames: string | null;
  sourceName: string | null;
  requirement: string | null;
  statusCode: string;
  statusName: string;
  typeName: string | null;
  generatedByName: string | null;
  assignedName: string | null;
  createdByName: string | null;
  /** INR a month. */
  monthlyExpectedRevenue: number | null;
  nextFollowUpDate: string | null;
  /** Created date of the lead (yyyy-MM-dd). */
  leadDate: string;
  closingDate: string | null;
  agingDays: number;
  /** The order made from the lead, if any. */
  saleId: string | null;
  saleNumber: string | null;
  /** The lead's latest quotation (QT-…) and its status: Pending, Approved (saleId is then its order) or Rejected. */
  quoteId: string | null;
  quoteNumber: string | null;
  quoteStatus: string | null;
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export type AdminLeadsPage = PagedResult<AdminLead>;

/** Query string of GET api/admin/leads. */
export interface AdminLeadQuery {
  search?: string;
  statusId?: string;
  productId?: string;
  assignedId?: string;
  generatedById?: string;
  from?: string;
  to?: string;
  sortBy?: 'leadNumber' | 'leadDate' | 'company' | 'revenue' | 'aging';
  sortDirection?: 'asc' | 'desc';
  page?: number;
  pageSize?: number;
}

export interface AdminLeadOption {
  id: string;
  name: string;
  isActive: boolean;
}

/** GET api/admin/leads/options: the filters of the Leads page. */
export interface AdminLeadOptions {
  statuses: AdminLeadOption[];
  products: AdminLeadOption[];
  salesUsers: AdminLeadOption[];
}
