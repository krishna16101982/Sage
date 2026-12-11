import type { PagedResult } from './api.interface';
import type { DurationUnit } from './catalog.interface';

export type SaleStatus = 'Active' | 'Cancelled';
export type SaleScope = 'mine' | 'team';

/** Mirrors the User API's SaleDto. Amounts are INR; dates are 'yyyy-MM-dd'. */
export interface Sale {
  id: string;
  saleNumber: string;
  customerId: string;
  customerName: string;
  categoryName: string;
  productName: string;
  planName: string;
  /** Module / Solution of the order, or null. */
  moduleName: string | null;
  sellerId: string;
  sellerName: string;
  quantity: number;
  unitPrice: number;
  unitCost: number;
  listAmount: number;
  saleAmount: number;
  discountAmount: number;
  discountPercent: number;
  costAmount: number;
  margin: number;
  durationUnit: DurationUnit;
  durationCount: number;
  startDate: string;
  renewalDate: string;
  status: SaleStatus;
  notes: string | null;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
  cancelledByName: string | null;
  cancelReason: string | null;
  /** A cancellation request is waiting for the manager. */
  hasPendingCancelRequest: boolean;
  /** Saved with the New order form (it can be edited while active). */
  hasOrderForm: boolean;
  /** Order form tracking: stored status (1 Draft, 2 Sent to DocuSign, 3 Signed) and the one shown (CANCELLED for a cancelled
   * sale). Null for a sale from the simple page. */
  trackingStatusId: number | null;
  trackingCode: 'DRAFT' | 'SENT_DOCUSIGN' | 'SIGNED' | 'CANCELLED' | null;
  trackingName: string | null;
  freeMonths: number;
  /** Sale amount + GST. */
  totalAmount: number;
  /** The lead this order was made from, if any. */
  leadNumber: string | null;
  leadId: string | null;
  /** Quotations: Pending, Approved or Rejected; null for an order saved directly. quoteNumber is the QT number (saleNumber
   * is the same until it is approved, then the order number). */
  quoteStatus: QuoteStatus | null;
  quoteNumber: string | null;
  /** When and by whom it was approved or rejected. */
  quoteDecidedAtUtc: string | null;
  quoteDecidedByName: string | null;
  /** Cancellation requests for this sale, newest first (sale details only). */
  cancelRequests?: CancelRequest[];
}

export type CancelRequestStatus = 'Pending' | 'Approved' | 'Rejected';

/** A sales person's request to cancel one of their sales; the manager approves or rejects it. */
export interface CancelRequest {
  id: string;
  saleId: string;
  saleNumber: string;
  customerName: string;
  productName: string;
  saleAmount: number;
  requestedById: string;
  requestedByName: string;
  reason: string;
  status: CancelRequestStatus;
  requestedAtUtc: string;
  decidedByName: string | null;
  decidedAtUtc: string | null;
  decisionNote: string | null;
}

/** A page of sales plus totals of the matching ACTIVE sales. */
export interface SalesPage extends PagedResult<Sale> {
  totalSaleAmount: number;
  totalMargin: number;
}

/** Body of POST /api/user/sales. Give saleAmount OR discountAmount; price and cost come from the price list. */
export interface SaleInput {
  customerId: string;
  planId: number;
  quantity: number;
  saleAmount?: number;
  discountAmount?: number;
  durationUnit?: DurationUnit;
  durationCount?: number;
  startDate: string;
  renewalDate?: string;
  notes?: string;
}

export type QuoteStatus = 'Pending' | 'Approved' | 'Rejected';

/** One row of a quotation's log: Created (newValue = QT number), Status (oldValue → newValue; note = the order number when
 * approved) or Comment (newValue = the comment). */
export interface QuotationUpdate {
  id: number;
  kind: 'Created' | 'Status' | 'Comment' | 'Tracking';
  oldValue: string | null;
  newValue: string | null;
  note: string | null;
  byId: string;
  byName: string;
  createdAtUtc: string;
}

export interface SaleQuery {
  /** true: quotations (Quotations page) instead of orders; quoteStatus narrows them. */
  quotes?: boolean;
  quoteStatus?: QuoteStatus;
  scope?: SaleScope;
  sellerId?: string;
  search?: string;
  status?: SaleStatus;
  soldFrom?: string;
  soldTo?: string;
  page?: number;
  pageSize?: number;
  sortBy?: 'soldAt' | 'saleNumber' | 'customer' | 'product' | 'saleAmount' | 'renewalDate';
  sortDirection?: 'asc' | 'desc';
}

export interface TeamMember {
  id: string;
  name: string;
  username: string;
  status: string;
  /** May ask for their sales to be cancelled. */
  canRequestCancellation: boolean;
  /** Their requests waiting for the manager. */
  pendingRequests: number;
}
