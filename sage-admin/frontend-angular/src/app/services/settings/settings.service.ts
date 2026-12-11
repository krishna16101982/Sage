import { Injectable, inject } from '@angular/core';
import type { CompanyApiCheck, Setting } from '../../shared/interfaces/audit-setting.interface';
import { GlobalRestService } from '../rest/global-rest-service';

/** /api/admin/settings — application settings. */
@Injectable({ providedIn: 'root' })
export class SettingsService {
  private readonly rest = inject(GlobalRestService);
  private readonly base = '/api/admin/settings';

  list = () => this.rest.get<Setting[]>(this.base);
  update = (key: string, value: string) => this.rest.put<Setting>(`${this.base}/${encodeURIComponent(key)}`, { value });
  /** Logs in to the i2k2 company API now and says whether it worked (the login token never reaches the browser). */
  checkCompanyApi = () => this.rest.get<CompanyApiCheck>('/api/admin/company-api/check');
}
