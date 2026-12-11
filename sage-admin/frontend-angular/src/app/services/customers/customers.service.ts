import { Injectable, inject } from '@angular/core';
import type { PagedResult } from '../../shared/interfaces/api.interface';
import type { CompanyOptions } from '../../shared/interfaces/company-details.interface';
import type { Customer, CustomerInput, CustomerQuery } from '../../shared/interfaces/customer.interface';
import { GlobalRestService, toQuery } from '../rest/global-rest-service';

/** /api/admin/customers — customers (shared with the User Panel): list, add, edit. */
@Injectable({ providedIn: 'root' })
export class CustomersService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/admin/customers';

  list = (q: CustomerQuery) => this.rest.get<PagedResult<Customer>>(`${this.base}${toQuery(q)}`);
  /** The company page's drop-downs. */
  options = () => this.rest.get<CompanyOptions>(`${this.base}/options`);
  get = (id: string) => this.rest.get<Customer>(`${this.base}/${id}`);
  create = (data: CustomerInput) => this.rest.post<Customer>(this.base, data);
  update = (id: string, data: CustomerInput) => this.rest.put<Customer>(`${this.base}/${id}`, data);
}
