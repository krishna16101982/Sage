import { Component, OnDestroy, OnInit, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Modal } from '../../../../component/modal/modal';
import { AuthService } from '../../../../services/auth/auth.service';
import { CustomersService } from '../../../../services/customers/customers.service';
import { errorText } from '../../../../services/rest/global-rest-service';
import type { Customer, I2k2CompanyMatch } from '../../../../shared/interfaces/customer.interface';
import { CustomersForm } from '../../../customers/customers-form/customers-form.component';

/**
 * Company field of the sale page: search companies, or add a new one in a dialog. Two-way: [(customer)].
 * Signed in through i2k2, the search is i2k2's (not Sage's list); picking one gives the Sage company for it (found,
 * linked, or added to Sage from i2k2's details; never added to i2k2 again).
 */
@Component({
  selector: 'app-customer-picker',
  imports: [FormsModule, Modal, CustomersForm],
  templateUrl: './customer-picker.component.html',
})
export class CustomerPicker implements OnInit, OnDestroy {
  readonly customer = model<Customer | null>(null);
  private readonly service = inject(CustomersService);
  private readonly auth = inject(AuthService);
  /** Signed in through i2k2: search i2k2's companies. */
  readonly i2k2 = this.auth.usesI2k2;
  readonly i2k2Results = signal<I2k2CompanyMatch[] | null>(null);
  readonly picking = signal(false);
  private run = 0;

  search = '';
  readonly results = signal<Customer[] | null>(null);
  readonly searching = signal(false);
  readonly error = signal<string | null>(null);
  readonly adding = signal(false);
  private timer: ReturnType<typeof setTimeout> | undefined;

  ngOnInit(): void {
    void this.auth.ensureOptions();
  }

  changed(): void {
    clearTimeout(this.timer);
    this.run++;
    const term = this.search.trim();
    if (term.length < (this.i2k2() ? 3 : 2)) { // i2k2 searches from 3 letters
      this.results.set(null);
      this.i2k2Results.set(null);
      this.searching.set(false);
      return;
    }
    this.timer = setTimeout(() => this.find(term), 250);
  }

  private async find(term: string): Promise<void> {
    const run = ++this.run;
    this.searching.set(true);
    this.error.set(null);
    try {
      if (this.i2k2()) {
        const found = await this.service.i2k2Search(term);
        if (run === this.run) this.i2k2Results.set(found);
      } else {
        const page = await this.service.list({ search: term, pageSize: 8 });
        if (run === this.run) this.results.set(page.items);
      }
    } catch (err) {
      if (run === this.run) this.error.set(errorText(err, this.i2k2() ? 'Unable to search companies in i2k2.' : 'Unable to search companies.'));
    } finally {
      if (run === this.run) this.searching.set(false);
    }
  }

  /** An i2k2 company: the Sage company for it, then chosen. */
  async chooseI2k2(m: I2k2CompanyMatch): Promise<void> {
    if (this.picking()) return;
    this.picking.set(true);
    this.error.set(null);
    try {
      this.choose(await this.service.useI2k2Company(m.i2k2CompanyId));
    } catch (err) {
      this.error.set(errorText(err, 'Unable to use this i2k2 company.'));
    } finally {
      this.picking.set(false);
    }
  }

  choose(c: Customer): void {
    this.customer.set(c);
    this.search = '';
    this.results.set(null);
    this.i2k2Results.set(null);
  }

  added(c: Customer): void {
    this.adding.set(false);
    this.choose(c);
  }

  ngOnDestroy(): void {
    clearTimeout(this.timer);
  }
}
