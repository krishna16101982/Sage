import type { CompanyDetails, CompanyDetailsNames } from './company-details.interface';

/** Mirrors the User API's CustomerDto. Customers are shared by every sales user. */
export interface Customer extends CompanyDetails, CompanyDetailsNames {
  id: string;
  name: string;
  contactPerson: string | null;
  contactDesignation: string | null;
  email: string | null;
  phone: string | null;
  gstin: string | null;
  address: string | null;
  city: string | null;
  state: string | null;
  country: string;
  createdAtUtc: string;
  createdByName: string | null;
  /** Active sales to this customer (all sellers). */
  saleCount: number;
  /** The company's id in i2k2 (added through i2k2), or null. */
  i2k2CompanyId: number | null;
}

/** GET /api/user/customers/i2k2?search=: one company found in i2k2 (signing in through i2k2). */
export interface I2k2CompanyMatch {
  i2k2CompanyId: number;
  name: string;
  /** The contact person, to tell companies of the same name apart. */
  contactName: string | null;
  /** The Sage company already linked to it, if any. */
  sageId: string | null;
}

/** GET /api/user/customers/i2k2/{id}: one i2k2 company's details, to fill a form. */
export interface I2k2CompanyDetails {
  i2k2CompanyId: number;
  companyName: string | null;
  /** The contact person. */
  contactName: string | null;
  email: string | null;
  /** 10 digits, or null when i2k2's number is not a phone number. */
  phone: string | null;
  address: string | null;
  city: string | null;
  state: string | null;
  country: string | null;
  sageId: string | null;
  /** True: the details saved in Sage (the company is already there); false: i2k2's. */
  fromSage: boolean;
}

/** POST /api/user/customers/i2k2/{id} from the lead form: the details to save on the company (empty = keep). */
export interface I2k2CompanyInput {
  name?: string | null;
  contactPerson?: string | null;
  email?: string | null;
  phone?: string | null;
  address?: string | null;
  city?: string | null;
  state?: string | null;
  country?: string | null;
}

/** One value of an i2k2 list (GET /api/user/company-api/lists and /cities). Ids are i2k2's, as text. */
/** GET /api/user/places/...: one state or city of Sage's lists (Admin Panel > Settings > States and cities). */
export interface PlaceOption {
  id: number;
  name: string;
}

export interface I2k2ListItem {
  id: string;
  name: string;
}

/** GET /api/user/company-api/lists: the Add company page's lists when signing in through i2k2. */
export interface I2k2Lists {
  states: I2k2ListItem[];
  industries: I2k2ListItem[];
  /** Empty when i2k2 could not give it (then it is not required). */
  businessTypes: I2k2ListItem[];
  customerTypes: I2k2ListItem[];
  warnings: string[];
}

/** The company page's extra fields are optional here: the older quick add sends none of them. */
export interface CustomerInput extends Partial<CompanyDetails> {
  name: string;
  contactPerson?: string;
  contactDesignation?: string;
  email?: string;
  phone?: string;
  gstin?: string;
  address?: string;
  city?: string;
  state?: string;
  country?: string;
  /** Add company through i2k2: the chosen i2k2 values (the server reads their names from i2k2). */
  i2k2StateId?: string | null;
  i2k2CityId?: string | null;
  i2k2IndustryId?: string | null;
  i2k2BusinessTypeId?: string | null;
  i2k2CustomerTypeId?: string | null;
}

export interface CustomerQuery {
  page?: number;
  pageSize?: number;
  search?: string;
  sortBy?: 'name' | 'city' | 'createdAtUtc';
  sortDirection?: 'asc' | 'desc';
}
