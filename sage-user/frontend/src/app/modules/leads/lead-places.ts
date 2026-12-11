import { computed, inject, signal } from '@angular/core';
import { AuthService } from '../../services/auth/auth.service';
import { CustomersService } from '../../services/customers/customers.service';
import { errorText } from '../../services/rest/global-rest-service';
import type { I2k2ListItem } from '../../shared/interfaces/customer.interface';

/**
 * State and City drop-downs of the lead pages, like Add company: signed in through i2k2, the states come from i2k2 and
 * the cities of the chosen state too (Industries as well, needed when the lead adds a new company). The lead keeps the
 * names (Leads.ClientState / ClientCity), so a saved name that is not in i2k2's list is still offered and not lost.
 * Not signed in through i2k2 (on() false): the pages keep plain text boxes.
 * Create it in a field of a component (it uses inject()).
 */
export class LeadPlaces {
  private readonly auth = inject(AuthService);
  private readonly customers = inject(CustomersService);

  readonly on = computed(() => this.auth.usesI2k2());
  readonly states = signal<I2k2ListItem[]>([]);
  readonly cities = signal<I2k2ListItem[]>([]);
  readonly industries = signal<I2k2ListItem[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  private run = 0;

  /** Loads i2k2's lists (once), then the cities of the state already on the form. */
  async load(stateName: string): Promise<void> {
    await this.auth.ensureOptions();
    if (!this.on()) return;
    if (this.states().length === 0) {
      this.loading.set(true);
      this.error.set(null);
      try {
        const lists = await this.customers.i2k2Lists();
        this.states.set(lists.states);
        this.industries.set(lists.industries);
      } catch (err) {
        this.error.set(errorText(err, 'The states could not be loaded from i2k2.'));
      } finally {
        this.loading.set(false);
      }
    }
    await this.stateChosen(stateName);
  }

  /** A state was chosen (by name): its cities from i2k2. */
  async stateChosen(stateName: string): Promise<void> {
    const run = ++this.run;
    this.cities.set([]);
    const id = this.idOf(this.states(), stateName);
    if (!id) return;
    this.loading.set(true);
    try {
      const cities = await this.customers.i2k2Cities(id);
      if (run === this.run) this.cities.set(cities);
    } catch (err) {
      if (run === this.run) this.error.set(errorText(err, 'The cities could not be loaded from i2k2.'));
    } finally {
      if (run === this.run) this.loading.set(false);
    }
  }

  /** i2k2's id of a name in the list (names compared without case), or null. */
  idOf(list: I2k2ListItem[], name: string | null | undefined): string | null {
    const n = (name ?? '').trim().toLowerCase();
    return n ? list.find((v) => v.name.trim().toLowerCase() === n)?.id ?? null : null;
  }

  /** The list's names, plus the saved name when the list does not have it. */
  names(list: I2k2ListItem[], saved: string | null | undefined): string[] {
    const names = list.map((v) => v.name);
    const s = (saved ?? '').trim();
    return s && this.idOf(list, s) === null ? [s, ...names] : names;
  }

  /** The empty option's text. */
  wait(what: 'state' | 'city', stateName: string): string {
    if (what === 'city' && !stateName) return 'Choose the state first';
    if (this.loading()) return 'Loading from i2k2...';
    if (this.error()) return 'Not loaded from i2k2';
    return what === 'state' ? '— Select State —' : '— Select City —';
  }
}
