/** Which contact gets the monitoring (Cacti / Zabbix) login. */
export type MonitoringContact = 'Primary' | 'IT' | 'Finance';

/**
 * The company page's fields beyond the name, primary contact, GSTIN and address (the API's CompanyDetailsInput).
 * List values are ids from Admin > Settings > Lists; the two managers are sales users' ids.
 */
export interface CompanyDetails {
  pincode: string | null;
  pan: string | null;
  cin: string | null;
  tan: string | null;
  industryId: number | null;
  businessTypeId: number | null;
  customerTypeId: number | null;
  itContactName: string | null;
  itContactEmail: string | null;
  itContactPhone: string | null;
  financeContactName: string | null;
  financeContactEmail: string | null;
  financeContactPhone: string | null;
  monitoringContact: MonitoringContact | null;
  /** Edit page only: our selling company. */
  companyForId: number | null;
  clientTypeId: number | null;
  distributorId: number | null;
  keyAccountManagerId: string | null;
  accountManagerId: string | null;
}

/** The names that come back with the ids (CompanyDetailsView). */
export interface CompanyDetailsNames {
  industryName: string | null;
  businessTypeName: string | null;
  customerTypeName: string | null;
  companyForName: string | null;
  clientTypeName: string | null;
  distributorName: string | null;
  keyAccountManagerName: string | null;
  accountManagerName: string | null;
}

/** One value of a company page list; turned-off values are shown only on the companies that already have them. */
export interface CompanyListOption {
  id: number;
  name: string;
  isActive: boolean;
}

export interface CompanyPersonOption {
  id: string;
  name: string;
  isActive: boolean;
}

/** GET .../customers/options: the company page's drop-downs. */
export interface CompanyOptions {
  companyFor: CompanyListOption[];
  clientTypes: CompanyListOption[];
  distributors: CompanyListOption[];
  industries: CompanyListOption[];
  businessTypes: CompanyListOption[];
  customerTypes: CompanyListOption[];
  salesUsers: CompanyPersonOption[];
}
