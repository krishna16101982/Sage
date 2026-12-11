import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { CustomersService } from '../../../services/customers/customers.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { CompanyListOption, CompanyOptions, CompanyPersonOption, MonitoringContact } from '../../../shared/interfaces/company-details.interface';
import type { Customer, CustomerInput } from '../../../shared/interfaces/customer.interface';

/**
 * Company form (the old portal's company page), used by the Add page (no `customer`) and the Edit page.
 *   Add: company details and the primary, IT and finance contacts.
 *   Edit: the same, plus company for, client type, distributor, key account manager and account manager (optional).
 * Drop-down values come from Settings > Lists. Fields marked * are required here, on the form.
 */
@Component({
  selector: 'app-customers-form',
  imports: [FormsModule, RouterLink, Alert],
  templateUrl: './customers-form.component.html',
  styles: [`
    .company-form { container-type: inline-size; }
    .cf-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 0.875rem; }
    .cf-wide { grid-column: span 2; }
    @container (max-width: 44rem) { .cf-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @container (max-width: 28rem) { .cf-grid { grid-template-columns: 1fr; } .cf-wide { grid-column: auto; } }
    .req { color: var(--color-danger); }
    .cf-monitoring { display: flex; align-items: center; gap: 0.75rem; font-size: 0.8125rem; }
  `],
})
export class CustomersForm implements OnInit {
  /** The company to edit; empty = add a new one. */
  readonly customer = input<Customer | null>(null);
  /** Emits the created or saved company. */
  readonly saved = output<Customer>();
  private readonly service = inject(CustomersService);

  readonly options = signal<CompanyOptions | null>(null);

  // Company's details
  name = '';
  state = '';
  city = '';
  address = '';
  pincode = '';
  country = 'India';
  gstin = '';
  pan = '';
  cin = '';
  tan = '';
  industryId: number | null = null;
  businessTypeId: number | null = null;
  customerTypeId: number | null = null;
  // Primary contact / CEO
  contactPerson = '';
  contactDesignation = '';
  email = '';
  phone = '';
  // IT and finance contacts
  itContactName = '';
  itContactEmail = '';
  itContactPhone = '';
  financeSameAsIt = false;
  financeContactName = '';
  financeContactEmail = '';
  financeContactPhone = '';
  monitoringContact: MonitoringContact | null = null;
  // Edit page only
  companyForId: number | null = null;
  clientTypeId: number | null = null;
  distributorId: number | null = null;
  keyAccountManagerId: string | null = null;
  accountManagerId: string | null = null;

  readonly error = signal<string | null>(null);
  readonly busy = signal(false);

  async ngOnInit(): Promise<void> {
    const c = this.customer();
    if (c) {
      this.name = c.name;
      this.state = c.state ?? '';
      this.city = c.city ?? '';
      this.address = c.address ?? '';
      this.pincode = c.pincode ?? '';
      this.country = c.country || 'India';
      this.gstin = c.gstin ?? '';
      this.pan = c.pan ?? '';
      this.cin = c.cin ?? '';
      this.tan = c.tan ?? '';
      this.industryId = c.industryId;
      this.businessTypeId = c.businessTypeId;
      this.customerTypeId = c.customerTypeId;
      this.contactPerson = c.contactPerson ?? '';
      this.contactDesignation = c.contactDesignation ?? '';
      this.email = c.email ?? '';
      this.phone = c.phone ?? '';
      this.itContactName = c.itContactName ?? '';
      this.itContactEmail = c.itContactEmail ?? '';
      this.itContactPhone = c.itContactPhone ?? '';
      this.financeContactName = c.financeContactName ?? '';
      this.financeContactEmail = c.financeContactEmail ?? '';
      this.financeContactPhone = c.financeContactPhone ?? '';
      this.financeSameAsIt = !!this.itContactName && this.financeContactName === this.itContactName
        && this.financeContactEmail === this.itContactEmail && this.financeContactPhone === this.itContactPhone;
      this.monitoringContact = c.monitoringContact;
      this.companyForId = c.companyForId;
      this.clientTypeId = c.clientTypeId;
      this.distributorId = c.distributorId;
      this.keyAccountManagerId = c.keyAccountManagerId;
      this.accountManagerId = c.accountManagerId;
    }
    try {
      this.options.set(await this.service.options());
    } catch (err) {
      this.error.set(errorText(err, 'The drop-down lists could not be loaded.'));
    }
  }

  /** Active values, plus the company's current one even when it has been turned off. */
  choices<T extends CompanyListOption | CompanyPersonOption>(list: T[] | undefined, current: T['id'] | null): T[] {
    return (list ?? []).filter((o) => o.isActive || o.id === current);
  }

  /** A turned-off value (still on this company) is marked. */
  label(o: CompanyListOption | CompanyPersonOption): string {
    return o.isActive ? o.name : `${o.name} (inactive)`;
  }

  /** The required fields (marked *) that are still empty. */
  private missing(): string[] {
    const m: string[] = [];
    const need = (value: unknown, label: string) => {
      if (value === null || value === undefined || String(value).trim() === '') m.push(label);
    };
    need(this.name, 'company name');
    need(this.state, 'state');
    need(this.city, 'city');
    need(this.pincode, 'pin code');
    need(this.industryId, 'industry');
    need(this.businessTypeId, 'business type');
    need(this.customerTypeId, 'type of customer');
    need(this.contactPerson, 'primary contact name');
    need(this.email, 'primary contact email');
    need(this.phone, 'primary contact phone');
    need(this.itContactName, 'IT contact name');
    need(this.itContactEmail, 'IT contact email');
    need(this.itContactPhone, 'IT contact phone');
    return m;
  }

  async submit(): Promise<void> {
    this.error.set(null);
    const missing = this.missing();
    if (missing.length) return this.error.set(`Fill in: ${missing.join(', ')}.`);

    const text = (v: string) => v.trim() || null;
    const finance = this.financeSameAsIt
      ? { name: this.itContactName, email: this.itContactEmail, phone: this.itContactPhone }
      : { name: this.financeContactName, email: this.financeContactEmail, phone: this.financeContactPhone };
    const existing = this.customer();
    const body: CustomerInput = {
      name: this.name,
      contactPerson: this.contactPerson || undefined,
      contactDesignation: this.contactDesignation || undefined,
      email: this.email || undefined,
      phone: this.phone || undefined,
      gstin: this.gstin || undefined,
      address: this.address || undefined,
      city: this.city || undefined,
      state: this.state || undefined,
      country: this.country || undefined,
      pincode: text(this.pincode),
      pan: text(this.pan),
      cin: text(this.cin),
      tan: text(this.tan),
      industryId: this.industryId,
      businessTypeId: this.businessTypeId,
      customerTypeId: this.customerTypeId,
      itContactName: text(this.itContactName),
      itContactEmail: text(this.itContactEmail),
      itContactPhone: text(this.itContactPhone),
      financeContactName: text(finance.name),
      financeContactEmail: text(finance.email),
      financeContactPhone: text(finance.phone),
      monitoringContact: this.monitoringContact,
      // Shown on the edit page only; a new company starts without them.
      companyForId: existing ? this.companyForId : null,
      clientTypeId: existing ? this.clientTypeId : null,
      distributorId: existing ? this.distributorId : null,
      keyAccountManagerId: existing ? this.keyAccountManagerId : null,
      accountManagerId: existing ? this.accountManagerId : null,
    };
    this.busy.set(true);
    try {
      this.saved.emit(existing ? await this.service.update(existing.id, body) : await this.service.create(body));
    } catch (err) {
      this.error.set(errorText(err));
    } finally {
      this.busy.set(false);
    }
  }
}
