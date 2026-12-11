/** Mirrors the Admin API's LeadListValueDto: one value of a lead list (product, lead source, billing cycle). */
export interface LeadListValue {
  id: number;
  /** Product, Source or BillingCycle. */
  list: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
  /** Leads that use this value. */
  usedBy: number;
  /** Products: the product category (SaaS, Cyber Security, ...); null = none. */
  categoryId: number | null;
  categoryName: string | null;
  updatedAtUtc: string | null;
}

/** A product category, for the Products list's category drop-down. */
export interface LeadListCategory {
  id: number;
  name: string;
  isActive: boolean;
}

export interface LeadList {
  list: string;
  label: string;
  values: LeadListValue[];
  /** Products only: the product categories to choose from. */
  categories?: LeadListCategory[] | null;
}

export interface LeadListValueInput {
  list: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
  /** Products only: the product category (null = none). */
  categoryId?: number | null;
}
