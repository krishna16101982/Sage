import { Injectable, inject } from '@angular/core';
import type { PagedResult } from '../../shared/interfaces/api.interface';
import type { CompanyOptions } from '../../shared/interfaces/company-details.interface';
import type { Customer, CustomerInput, CustomerQuery, I2k2CompanyDetails, I2k2CompanyInput, I2k2CompanyMatch, I2k2ListItem, I2k2Lists, PlaceOption } from '../../shared/interfaces/customer.interface';
import { GlobalRestService, toQuery } from '../rest/global-rest-service';

/** /api/user/customers — shared customers: search and add. */
@Injectable({ providedIn: 'root' })
export class CustomersService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/user/customers';

  list = (q: CustomerQuery) => this.rest.get<PagedResult<Customer>>(`${this.base}${toQuery(q)}`);
  /** The company page's drop-downs. */
  options = () => this.rest.get<CompanyOptions>(`${this.base}/options`);
  get = (id: string) => this.rest.get<Customer>(`${this.base}/${id}`);
  create = (data: CustomerInput) => this.rest.post<Customer>(this.base, data);
  /** Everything on the company page except the name. */
  update = (id: string, data: CustomerInput) => this.rest.put<Customer>(`${this.base}/${id}`, data);
  /** Signing in through i2k2: the Add company page's lists from i2k2 (states, industries, business types, types of customer). */
  i2k2Lists = () => this.rest.get<I2k2Lists>('/api/user/company-api/lists');
  /** Sign-in from Sage's own database: the State and City drop-downs (Admin Panel > Settings > States and cities). */
  states = () => this.rest.get<PlaceOption[]>('/api/user/places/states');
  stateCities = (stateId: number) => this.rest.get<PlaceOption[]>(`/api/user/places/states/${stateId}/cities`);
  /** The i2k2 cities of one state (its i2k2 state id). */
  i2k2Cities = (stateId: string) => this.rest.get<I2k2ListItem[]>(`/api/user/company-api/cities${toQuery({ stateId })}`);
  /** Signing in through i2k2: companies found in i2k2 (not Sage's list). */
  i2k2Search = (search: string) => this.rest.get<I2k2CompanyMatch[]>(`${this.base}/i2k2${toQuery({ search })}`);
  /** Signing in through i2k2: one i2k2 company's details, to fill a form. */
  i2k2Company = (i2k2CompanyId: number) => this.rest.get<I2k2CompanyDetails>(`${this.base}/i2k2/${i2k2CompanyId}`);
  /**
   * Signing in through i2k2: the Sage company for an i2k2 company (found, linked, or added to Sage from i2k2's details).
   * With details (the lead form), they are saved on it; the old ones are kept in the company's history.
   */
  useI2k2Company = (i2k2CompanyId: number, details?: I2k2CompanyInput) =>
    this.rest.post<Customer>(`${this.base}/i2k2/${i2k2CompanyId}`, details ?? {});
}
