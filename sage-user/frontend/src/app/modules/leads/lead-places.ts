import { computed, inject, signal } from '@angular/core';
import { AuthService } from '../../services/auth/auth.service';
import { CustomersService } from '../../services/customers/customers.service';
import { errorText } from '../../services/rest/global-rest-service';
import type { I2k2ListItem } from '../../shared/interfaces/customer.interface';

/**
 * State and City drop-downs of Add company / Edit company and the lead pages.
 * Signed in through i2k2 (on() true): the states come from i2k2 and the cities of the chosen state too (Industries as
 * well, needed when a lead adds a new company). Signed in from Sage's own database: Sage's lists (Admin Panel > Settings >
 * States and cities). The pages keep the names (Leads.ClientState / ClientCity, Customers.State / City), so a saved name
 * that is not in the list is still offered and not lost.
 * Create it in a field of a component (it uses inject()).
 */
export class LeadPlaces {
  private readonly auth = inject(AuthService);
  private readonly customers = inject(CustomersService);

  /** Signed in through i2k2: the lists come from i2k2. */
  readonly on = computed(() => this.auth.usesI2k2());
  readonly states = signal<I2k2ListItem[]>([]);
  readonly cities = signal<I2k2ListItem[]>([]);
  readonly industries = signal<I2k2ListItem[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  private run = 0;
  /** Which source the states were loaded from ('i2k2' / 'sage'), so they load once. */
  private loadedFrom: string | null = null;

  /** ' from i2k2' or '' for the messages. */
  private from(): string {
    return this.on() ? ' from i2k2' : '';
  }

  /** Loads the states (once), then the cities of the state already on the form. */
  async load(stateName: string): Promise<void> {
    await this.auth.ensureOptions();
    const source = this.on() ? 'i2k2' : 'sage';
    if (this.loadedFrom !== source) {
      this.loading.set(true);
      this.error.set(null);
      try {
        if (this.on()) {
          const lists = await this.customers.i2k2Lists();
          this.states.set(lists.states);
          this.industries.set(lists.industries);
        } else {
          this.states.set((await this.customers.states()).map((s) => ({ id: String(s.id), name: s.name })));
          this.industries.set([]);
        }
        this.loadedFrom = source;
      } catch (err) {
        this.error.set(errorText(err, `The states could not be loaded${this.from()}.`));
      } finally {
        this.loading.set(false);
      }
    }
    await this.stateChosen(stateName);
  }

  /** A state was chosen (by name): its cities. */
  async stateChosen(stateName: string): Promise<void> {
    const run = ++this.run;
    this.cities.set([]);
    const id = this.idOf(this.states(), stateName);
    if (!id) return;
    this.loading.set(true);
    try {
      const cities = this.on()
        ? await this.customers.i2k2Cities(id)
        : (await this.customers.stateCities(Number(id))).map((c) => ({ id: String(c.id), name: c.name }));
      if (run === this.run) this.cities.set(cities);
    } catch (err) {
      if (run === this.run) this.error.set(errorText(err, `The cities could not be loaded${this.from()}.`));
    } finally {
      if (run === this.run) this.loading.set(false);
    }
  }

  /** The id of a name in the list (names compared without case), or null. */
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
    if (this.loading()) return `Loading${this.from()}...`;
    if (this.error()) return `Not loaded${this.from()}`;
    return what === 'state' ? '— Select State —' : '— Select City —';
  }
}
