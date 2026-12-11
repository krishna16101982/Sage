import type { AdminOrderDetails } from './master.interface';
import type { PagedResult } from './api.interface';

export type SaleStatus = 'Active' | 'Cancelled';

/** Mirrors the Admin API's AdminSaleDto. Amounts are INR; dates are 'yyyy-MM-dd'. Sales are recorded in the User Panel. */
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
  sellerRole: 'SalesPerson' | 'SalesManager';
  /** The seller's manager when the sale was made (null for a manager's own sale). */
  managerName: string | null;
  quantity: number;
  unitPrice: number;
  unitCost: number;
  listAmount: number;
  saleAmount: number;
  discountAmount: number;
  discountPercent: number;
  costAmount: number;
  margin: number;
  durationUnit: string;
  durationCount: number;
  startDate: string;
  renewalDate: string;
  status: SaleStatus;
  notes: string | null;
  createdAtUtc: string;
  cancelledAtUtc: string | null;
  cancelledByName: string | null;
  cancelReason: string | null;
  /** GST on the sale amount (0 for a sale from the simple page) and the total the customer pays. */
  gstPercent: number;
  taxAmount: number;
  totalAmount: number;
  /** One Time Charge, before GST (single-sale view; 0 in lists). */
  otcAmount?: number;
  /** The price list's unit price when the seller changed the Sale Price (unitPrice); null otherwise. */
  priceListUnitPrice?: number | null;
  freeMonths: number;
  /** Order form tracking status (DRAFT, SENT_DOCUSIGN, SIGNED, CANCELLED) and its name; null for a sale from the simple page. */
  trackingCode: string | null;
  trackingName: string | null;
  /** The quotation it came from (QT-…) and its status: Pending / Rejected while it is a quotation, Approved once an order. */
  quoteNumber?: string | null;
  quoteStatus?: string | null;
  /** Order-form details (single-sale view only; null for a sale from the simple page). */
  orderDetails?: AdminOrderDetails | null;
}

/** A page of sales plus totals of every matching ACTIVE sale. */
export interface SalesPage extends PagedResult<Sale> {
  totalSaleAmount: number;
  totalMargin: number;
}

export interface SaleQuery {
  /** One sales person's sales. */
  sellerId?: string;
  /** Manager-wise: the manager's own sales plus their team's. */
  managerId?: string;
  customerId?: string;
  search?: string;
  status?: SaleStatus;
  soldFrom?: string;
  soldTo?: string;
  page?: number;
  pageSize?: number;
  sortBy?: 'soldAt' | 'saleNumber' | 'customer' | 'product' | 'seller' | 'saleAmount' | 'renewalDate';
  sortDirection?: 'asc' | 'desc';
}

/** Totals for one sales person, or for one manager with their team. Amounts cover active sales. */
export interface SalesSummaryRow {
  id: string;
  name: string;
  username: string;
  role: 'SalesPerson' | 'SalesManager';
  managerName: string | null;
  teamSize: number;
  saleCount: number;
  cancelledCount: number;
  quantity: number;
  listAmount: number;
  discountAmount: number;
  saleAmount: number;
  costAmount: number;
  margin: number;
}

export interface SellerOption {
  id: string;
  name: string;
  role: 'SalesPerson' | 'SalesManager';
  status: string;
  managerName: string | null;
}

/** One entry of a sale's log (GET /api/admin/sales/{id}/updates): quotation generated, tracking status, approved / rejected, comment. */
export interface SaleUpdate {
  id: number;
  kind: 'Created' | 'Tracking' | 'Status' | 'Comment';
  oldValue: string | null;
  newValue: string | null;
  /** Created: the old order number; Status: the order number when approved. */
  note: string | null;
  byName: string;
  createdAtUtc: string;
}
