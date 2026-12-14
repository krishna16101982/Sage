import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { Pagination } from '../../../component/pagination/pagination';
import { PermissionService } from '../../../services/permission/permission.service';
import { PlacesService } from '../../../services/places/places.service';
import { errorText } from '../../../services/rest/global-rest-service';
import { Perm } from '../../../shared/enumarations/permission-codes';
import type { PagedResult } from '../../../shared/interfaces/api.interface';
import type { PlaceCity, PlaceState } from '../../../shared/interfaces/place.interface';

/** The city being added or edited: an existing city's id, or null for a new one. */
interface CityDraft {
  id: number | null;
  stateId: number | null;
  name: string;
  isActive: boolean;
}

/** The state being added or edited. */
interface StateDraft {
  id: number | null;
  name: string;
  sortOrder: number;
  isActive: boolean;
}

/**
 * /settings/places — States and cities: the User Panel's State and City drop-downs (Add company, lead pages) when it
 * signs in from Sage's own database. Values are turned off, never removed; companies keep the names they were saved with.
 */
@Component({
  selector: 'app-places',
  imports: [FormsModule, RouterLink, Alert, Pagination],
  templateUrl: './places.component.html',
})
export class Places implements OnInit {
  private readonly service = inject(PlacesService);
  readonly canEdit = inject(PermissionService).has(Perm.SettingEdit);

  readonly states = signal<PlaceState[] | null>(null);
  readonly cities = signal<PagedResult<PlaceCity> | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly loadingCities = signal(false);

  // City filters
  stateId: number | null = null;
  search = '';
  status: '' | 'Active' | 'Inactive' = '';
  page = 1;
  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  readonly cityDraft = signal<CityDraft | null>(null);
  readonly stateDraft = signal<StateDraft | null>(null);
  readonly draftError = signal<string | null>(null);
  readonly saving = signal(false);

  /** States a city can be put in: active ones, plus the draft's own. */
  readonly stateChoices = computed(() => {
    const current = this.cityDraft()?.stateId ?? null;
    return (this.states() ?? []).filter((s) => s.isActive || s.id === current);
  });

  async ngOnInit(): Promise<void> {
    await Promise.all([this.loadStates(), this.loadCities()]);
  }

  private async loadStates(): Promise<void> {
    try {
      this.states.set(await this.service.states());
    } catch (err) {
      this.error.set(errorText(err, 'Unable to load the states.'));
    }
  }

  async loadCities(): Promise<void> {
    this.loadingCities.set(true);
    try {
      this.cities.set(await this.service.cities({
        page: this.page,
        pageSize: 20,
        stateId: this.stateId ?? undefined,
        search: this.search.trim() || undefined,
        status: this.status || undefined,
      }));
    } catch (err) {
      this.error.set(errorText(err, 'Unable to load the cities.'));
    } finally {
      this.loadingCities.set(false);
    }
  }

  /** A filter changed: back to page 1 (the search waits for a pause in typing). */
  filterChanged(debounce = false): void {
    this.page = 1;
    if (this.searchTimer) clearTimeout(this.searchTimer);
    if (debounce) this.searchTimer = setTimeout(() => this.loadCities(), 300);
    else void this.loadCities();
  }

  goTo(page: number): void {
    this.page = page;
    void this.loadCities();
  }

  private startEditing(): void {
    this.notice.set(null);
    this.draftError.set(null);
  }

  // ---- cities ----
  addCity(): void {
    this.startEditing();
    this.stateDraft.set(null);
    this.cityDraft.set({ id: null, stateId: this.stateId, name: '', isActive: true });
  }

  editCity(c: PlaceCity): void {
    this.startEditing();
    this.stateDraft.set(null);
    this.cityDraft.set({ id: c.id, stateId: c.stateId, name: c.name, isActive: c.isActive });
  }

  setCity<K extends keyof CityDraft>(field: K, value: CityDraft[K]): void {
    this.cityDraft.update((d) => (d ? { ...d, [field]: value } : d));
  }

  async saveCity(): Promise<void> {
    const d = this.cityDraft();
    if (!d || !d.stateId) return;
    this.saving.set(true);
    this.draftError.set(null);
    const body = { stateId: d.stateId, name: d.name.trim(), isActive: d.isActive };
    try {
      const saved = d.id === null ? await this.service.createCity(body) : await this.service.updateCity(d.id, body);
      this.cityDraft.set(null);
      this.notice.set(`${saved.name} (${saved.stateName}) saved.`);
      await Promise.all([this.loadCities(), this.loadStates()]);
    } catch (err) {
      this.draftError.set(errorText(err));
    } finally {
      this.saving.set(false);
    }
  }

  // ---- states ----
  addState(): void {
    this.startEditing();
    this.cityDraft.set(null);
    const next = (this.states() ?? []).reduce((max, s) => Math.max(max, s.sortOrder), 0);
    this.stateDraft.set({ id: null, name: '', sortOrder: next, isActive: true });
  }

  editState(s: PlaceState): void {
    this.startEditing();
    this.cityDraft.set(null);
    this.stateDraft.set({ id: s.id, name: s.name, sortOrder: s.sortOrder, isActive: s.isActive });
  }

  setState<K extends keyof StateDraft>(field: K, value: StateDraft[K]): void {
    this.stateDraft.update((d) => (d ? { ...d, [field]: value } : d));
  }

  async saveState(): Promise<void> {
    const d = this.stateDraft();
    if (!d) return;
    this.saving.set(true);
    this.draftError.set(null);
    const body = { name: d.name.trim(), sortOrder: d.sortOrder ?? 0, isActive: d.isActive };
    try {
      const saved = d.id === null ? await this.service.createState(body) : await this.service.updateState(d.id, body);
      this.stateDraft.set(null);
      this.notice.set(`${saved.name} saved.`);
      await Promise.all([this.loadStates(), this.loadCities()]);
    } catch (err) {
      this.draftError.set(errorText(err));
    } finally {
      this.saving.set(false);
    }
  }

  /** Cities filtered to one state (from the States table's city count). */
  showCitiesOf(s: PlaceState): void {
    this.stateId = s.id;
    this.filterChanged();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }
}
