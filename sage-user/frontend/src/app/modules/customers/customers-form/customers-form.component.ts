import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { CustomersService } from '../../../services/customers/customers.service';
import { errorText } from '../../../services/rest/global-rest-service';
import type { CompanyListOption, CompanyOptions, CompanyPersonOption, MonitoringContact } from '../../../shared/interfaces/company-details.interface';
import type { Customer, CustomerInput, I2k2ListItem, I2k2Lists } from '../../../shared/interfaces/customer.interface';
import { AuthService } from '../../../services/auth/auth.service';
import { LeadPlaces } from '../../leads/lead-places';

/** Same rules as the API (ValidationFunctions / CompanyDetails). */
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
/** 10 digits, optionally +91 or 0 first; spaces and dashes are ignored. */
const PHONE = /^(?:\+91|0)?[0-9]{10}$/;
/** Indian pin code: 6 digits, not starting with 0. */
const INDIA_PIN = /^[1-9][0-9]{5}$/;
const OTHER_PIN = /^[A-Za-z0-9][A-Za-z0-9 -]{1,8}[A-Za-z0-9]$/;

/**
 * Company form (the old portal's company page).
 *   Add (no `customer`): the Add company page (Cancel is a link back to the list) and the order form's / lead's
 *   "Add new company" dialog (Cancel emits `cancelled`): company details and the primary, IT and finance contacts.
 *   Edit (`customer` given): the same, plus company for, client type, distributor, key account manager and account
 *   manager (optional); the company name is read-only.
 *   View (`customer` and `readOnly`): every field read-only.
 * Drop-down values come from Admin > Settings > Lists. Fields marked * are required here, on the form.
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
    .cf-error { font-size: 0.75rem; font-weight: 400; color: var(--color-danger); }
    .field.cf-invalid { border-color: var(--color-danger); box-shadow: 0 0 0 1px var(--color-danger); }
    .cf-monitoring { display: flex; align-items: center; gap: 0.75rem; font-size: 0.8125rem; }
  `],
})
export class CustomersForm implements OnInit {
  /** Where Cancel goes; when not set, Cancel emits `cancelled` instead. */
  readonly cancelLink = input<string>();
  /** The company to edit or view; empty = add a new one. */
  readonly customer = input<Customer | null>(null);
  readonly readOnly = input(false);
  /** Emits the created or saved company. */
  readonly saved = output<Customer>();
  readonly cancelled = output<void>();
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

  // Adding a company while signed in through i2k2: state, city, industry, business type and type of customer come from
  // i2k2's lists, and the company is created in i2k2 first (the server does that), then in Sage with i2k2's company id.
  private readonly auth = inject(AuthService);
  readonly i2k2 = computed(() => this.auth.usesI2k2() && !this.customer());
  /** Signed in from Sage's own database: State and City from Sage's lists (Admin Panel > Settings > States and cities). */
  readonly places = new LeadPlaces();
  readonly fromSage = computed(() => !this.auth.usesI2k2());
  readonly i2k2Lists = signal<I2k2Lists | null>(null);
  readonly i2k2Cities = signal<I2k2ListItem[]>([]);
  readonly i2k2Loading = signal(false);
  readonly i2k2ListsFailed = signal(false);
  i2k2StateId: string | null = null;
  i2k2CityId: string | null = null;
  i2k2IndustryId: string | null = null;
  i2k2BusinessTypeId: string | null = null;
  i2k2CustomerTypeId: string | null = null;

  /** A new state: its cities from i2k2. */
  async onI2k2StateChange(): Promise<void> {
    this.i2k2CityId = null;
    this.i2k2Cities.set([]);
    if (!this.i2k2StateId) return;
    this.i2k2Loading.set(true);
    try {
      this.i2k2Cities.set(await this.service.i2k2Cities(this.i2k2StateId));
    } catch (err) {
      this.error.set(errorText(err, 'The cities could not be loaded from i2k2.'));
    } finally {
      this.i2k2Loading.set(false);
    }
  }

  /** The empty dropdowns' text while the i2k2 lists are not there: loading, or failed (the reason is in the message above). */
  i2k2Wait(): string {
    return this.i2k2ListsFailed() && !this.i2k2Loading() ? 'Not loaded from i2k2 (see the message above)' : 'Loading from i2k2...';
  }

  retryI2k2Lists(): void {
    this.error.set(null);
    void this.loadI2k2Lists();
  }

  private async loadI2k2Lists(): Promise<void> {
    this.i2k2Loading.set(true);
    this.i2k2ListsFailed.set(false);
    try {
      this.i2k2Lists.set(await this.service.i2k2Lists());
    } catch (err) {
      this.i2k2ListsFailed.set(true);
      this.error.set(errorText(err, 'The lists could not be loaded from i2k2.'));
    } finally {
      this.i2k2Loading.set(false);
    }
  }

  private nameIn(list: I2k2ListItem[] | undefined, id: string | null): string | undefined {
    return list?.find((i) => i.id === id)?.name;
  }

  /** A state was chosen from Sage's list: its cities, and the city is chosen again. */
  chooseState(name: string): void {
    this.state = name;
    this.city = '';
    void this.places.stateChosen(name);
  }

  async ngOnInit(): Promise<void> {
    await this.auth.ensureOptions(); // i2k2 or not, as the server says now
    if (this.i2k2()) void this.loadI2k2Lists();
    const c = this.customer();
    if (!c && this.fromSage()) void this.places.load('');
    if (c) {
      this.name = c.name;
      this.state = c.state ?? '';
      this.city = c.city ?? '';
      if (this.fromSage()) void this.places.load(this.state);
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

  /** True when the country is India (or empty): the pin code must then be 6 digits. */
  isIndia(): boolean {
    const c = this.country.trim().toLowerCase();
    return c === '' || c === 'india' || c === 'in';
  }

  /** What is wrong with a filled-in field (shown under it), or null. Empty required fields are listed on Save. */
  fieldError(field: 'pincode' | 'email' | 'phone' | 'itContactEmail' | 'itContactPhone' | 'financeContactEmail' | 'financeContactPhone'): string | null {
    const value = String(this[field] ?? '').trim();
    if (!value) return null;
    if (field === 'pincode')
      return this.isIndia() ? (INDIA_PIN.test(value) ? null : 'Enter a 6-digit pin code (numbers only).')
                            : (OTHER_PIN.test(value) ? null : 'Pin code: up to 10 letters, digits, spaces or dashes.');
    if (field.toLowerCase().endsWith('email')) return EMAIL.test(value) ? null : 'Enter a valid email address.';
    return PHONE.test(value.replace(/[\s-]/g, '')) ? null : 'Enter a 10-digit phone number.';
  }

  /**
   * Keeps wrong characters out while typing: a pin code takes only digits (6 for India), a phone only digits after an
   * optional + (up to +91 and 10 digits), an email no spaces.
   */
  typed(event: Event, field: 'pincode' | 'email' | 'phone' | 'itContactEmail' | 'itContactPhone' | 'financeContactEmail' | 'financeContactPhone'): void {
    const box = event.target as HTMLInputElement;
    let value = box.value;
    if (field === 'pincode') value = this.isIndia() ? value.replace(/\D/g, '').slice(0, 6) : value.replace(/[^A-Za-z0-9 -]/g, '').slice(0, 10);
    else if (field.toLowerCase().endsWith('email')) value = value.replace(/\s/g, '');
    else value = (value.trimStart().startsWith('+') ? '+' : '') + value.replace(/\D/g, '').slice(0, 12);
    if (value !== box.value) box.value = value;
    this[field] = value;
  }

  /** The fields filled in wrongly (format checks), for the message on Save. */
  private invalid(): string[] {
    const fields = [['pincode', 'pin code'], ['email', 'primary contact email'], ['phone', 'primary contact phone']] as const;
    const others = this.i2k2() ? [] : ([
      ['itContactEmail', 'IT contact email'], ['itContactPhone', 'IT contact phone'],
      ...(this.financeSameAsIt ? [] : [['financeContactEmail', 'finance contact email'], ['financeContactPhone', 'finance contact phone']] as const),
    ] as const);
    return [...fields, ...others].filter(([f]) => this.fieldError(f)).map(([, label]) => label);
  }

  /** The required fields (marked *) that are still empty. */
  private missing(): string[] {
    const m: string[] = [];
    const need = (value: unknown, label: string) => {
      if (value === null || value === undefined || String(value).trim() === '') m.push(label);
    };
    need(this.name, 'company name');
    if (this.i2k2()) {
      const lists = this.i2k2Lists();
      need(this.i2k2StateId, 'state');
      need(this.i2k2CityId, 'city');
      need(this.i2k2IndustryId, 'industry');
      // Required when i2k2 gave the list.
      if (lists?.businessTypes.length) need(this.i2k2BusinessTypeId, 'business type');
      if (lists?.customerTypes.length) need(this.i2k2CustomerTypeId, 'type of customer');
    } else {
      need(this.state, 'state');
      need(this.city, 'city');
      need(this.industryId, 'industry');
      need(this.businessTypeId, 'business type');
      need(this.customerTypeId, 'type of customer');
    }
    need(this.pincode, 'pin code');
    need(this.contactPerson, 'primary contact name');
    need(this.email, 'primary contact email');
    need(this.phone, 'primary contact phone');
    // The IT and finance contacts are optional (their email and phone are still checked when filled in).
    return m;
  }

  async submit(): Promise<void> {
    if (this.readOnly()) return;
    this.error.set(null);
    const missing = this.missing();
    if (missing.length) return this.error.set(`Fill in: ${missing.join(', ')}.`);
    const invalid = this.invalid();
    if (invalid.length) return this.error.set(`Correct: ${invalid.join(', ')}.`);

    const text = (v: string) => v.trim() || null;
    const finance = this.financeSameAsIt
      ? { name: this.itContactName, email: this.itContactEmail, phone: this.itContactPhone }
      : { name: this.financeContactName, email: this.financeContactEmail, phone: this.financeContactPhone };
    const existing = this.customer();
    const i2k2 = this.i2k2();
    if (i2k2) {
      // Names for the request (the server reads them from i2k2 again by id).
      this.state = this.nameIn(this.i2k2Lists()?.states, this.i2k2StateId) ?? '';
      this.city = this.nameIn(this.i2k2Cities(), this.i2k2CityId) ?? '';
    }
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
      ...(i2k2
        ? {
            industryId: null,
            businessTypeId: null,
            customerTypeId: null,
            i2k2StateId: this.i2k2StateId,
            i2k2CityId: this.i2k2CityId,
            i2k2IndustryId: this.i2k2IndustryId,
            i2k2BusinessTypeId: this.i2k2BusinessTypeId,
            i2k2CustomerTypeId: this.i2k2CustomerTypeId,
          }
        : {}),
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
