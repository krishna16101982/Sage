import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Alert } from '../../../component/alert/alert';
import { PermissionService } from '../../../services/permission/permission.service';
import { errorText } from '../../../services/rest/global-rest-service';
import { SettingsService } from '../../../services/settings/settings.service';
import type { CompanyApiCheck, Setting } from '../../../shared/interfaces/audit-setting.interface';
import { Perm } from '../../../shared/enumarations/permission-codes';
import { formatDateTime } from '../../../shared/utils/format';

/**
 * /settings — every setting, grouped by category. Each one shows what it does and its limits; with Setting.Edit the
 * value can be changed and saved on its own row (the API checks it again, and the change is audited).
 */
@Component({
  selector: 'app-settings-list',
  imports: [FormsModule, RouterLink, Alert],
  templateUrl: './settings-list.component.html',
})
export class SettingsList implements OnInit {
  private readonly service = inject(SettingsService);
  protected readonly dateTime = formatDateTime;
  readonly canEdit = inject(PermissionService).has(Perm.SettingEdit);
  readonly canSeeAudit = inject(PermissionService).has(Perm.AuditLogView);

  readonly settings = signal<Setting[] | null>(null);
  /** Values being edited, by key. */
  readonly drafts = signal<Record<string, string>>({});
  readonly saving = signal<string | null>(null);
  readonly rowError = signal<{ key: string; message: string } | null>(null);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  /** Company API (i2k2): the result of Check login. */
  readonly companyApi = signal<CompanyApiCheck | null>(null);
  readonly companyApiBusy = signal(false);

  /** Where the User Panel signs in, searches companies and adds them (shown in the Company API card, not in the list). */
  readonly loginSource = computed(() => this.settings()?.find((s) => s.key === SettingsList.LoginSourceKey) ?? null);
  static readonly LoginSourceKey = 'Auth.LoginSource';

  readonly groups = computed(() => {
    const groups: { category: string; items: Setting[] }[] = [];
    for (const s of (this.settings() ?? []).filter((x) => x.key !== SettingsList.LoginSourceKey)) {
      const g = groups.find((x) => x.category === s.category);
      if (g) g.items.push(s);
      else groups.push({ category: s.category, items: [s] });
    }
    return groups;
  });

  /** A text setting whose pattern is a fixed list, e.g. ^(Database|CompanyApi)$: its values, shown as a drop-down. */
  choices(s: Setting): string[] | null {
    const m = /^\^\(([A-Za-z0-9_]+(?:\|[A-Za-z0-9_]+)+)\)\$$/.exec(s.pattern ?? '');
    return m ? m[1].split('|') : null;
  }

  /** How a choice reads on the page. */
  choiceLabel(value: string): string {
    const labels: Record<string, string> = { Database: 'Sage database', CompanyApi: 'i2k2 company API' };
    return labels[value] ?? value;
  }

  /** Text settings longer than a line (the order form wording) are edited in a full-width text area. */
  isLong(s: Setting): boolean {
    return s.valueType === 'string' && (s.maxLength ?? 0) > 200;
  }

  async ngOnInit(): Promise<void> {
    try {
      const list = await this.service.list();
      this.settings.set(list);
      this.drafts.set(Object.fromEntries(list.map((s) => [s.key, s.value ?? ''])));
    } catch (err) {
      this.error.set(errorText(err, 'Unable to load settings.'));
    }
  }

  draft(key: string): string {
    return this.drafts()[key] ?? '';
  }

  setDraft(key: string, value: unknown): void {
    this.drafts.update((d) => ({ ...d, [key]: value === null || value === undefined ? '' : String(value) }));
    if (this.rowError()?.key === key) this.rowError.set(null);
  }

  isChanged(s: Setting): boolean {
    return this.draft(s.key).trim() !== (s.value ?? '');
  }

  /** "Whole number from 0 to 100", "Up to 5 characters", ... */
  limits(s: Setting): string {
    if (s.valueType === 'int') {
      if (s.minValue !== null && s.maxValue !== null) return `Whole number from ${s.minValue} to ${s.maxValue}`;
      if (s.minValue !== null) return `Whole number, at least ${s.minValue}`;
      if (s.maxValue !== null) return `Whole number, at most ${s.maxValue}`;
      return 'Whole number';
    }
    if (s.valueType === 'bool') return 'On or off';
    if (s.valueType === 'json') return 'JSON';
    return s.maxLength ? `Up to ${s.maxLength} characters` : 'Text';
  }

  reset(s: Setting): void {
    this.setDraft(s.key, s.value ?? '');
  }

  async save(s: Setting): Promise<void> {
    this.rowError.set(null);
    this.notice.set(null);
    this.saving.set(s.key);
    try {
      const updated = await this.service.update(s.key, this.draft(s.key));
      this.settings.update((list) => (list ?? []).map((x) => (x.key === s.key ? updated : x)));
      this.setDraft(s.key, updated.value ?? '');
      this.notice.set(`${updated.label} saved.`);
    } catch (err) {
      this.rowError.set({ key: s.key, message: errorText(err) });
    } finally {
      this.saving.set(null);
    }
  }

  /** Saves the data source after asking: everyone signed in to the User Panel has to sign in again. */
  async saveLoginSource(s: Setting): Promise<void> {
    const toApi = this.draft(s.key) === 'CompanyApi';
    const question = toApi
      ? 'Use the i2k2 company API? Sales users will sign in with their i2k2 email and password, and company search and Add company will go to i2k2. People signed in now should sign out and in again.'
      : 'Use the Sage database? Sales users will sign in with their Sage password, and companies will be searched and added in Sage only. People signed in now should sign out and in again.';
    if (!window.confirm(question)) return;
    await this.save(s);
  }

  /** Logs in to the company API with the server's CompanyApi settings and shows the result. */
  async checkCompanyApi(): Promise<void> {
    this.companyApiBusy.set(true);
    try {
      this.companyApi.set(await this.service.checkCompanyApi());
    } catch (err) {
      this.companyApi.set({ configured: true, connected: false, message: errorText(err), userId: null, name: null, email: null,
                            isManager: false, loggedInAtUtc: null, responseCode: null, httpStatus: null });
    } finally {
      this.companyApiBusy.set(false);
    }
  }
}
