import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { GlobalRestService } from '../rest/global-rest-service';
import type { AuthOptions, CurrentUser, LoginResponse } from '../../shared/interfaces/auth.interface';

/** Signed-in sales user and session actions. The session is restored from the refresh cookie when the app starts. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(GlobalRestService);
  private readonly router = inject(Router);

  /** The signed-in sales user, or null. */
  readonly user = signal<CurrentUser | null>(null);
  readonly isManager = computed(() => this.user()?.isManager ?? false);
  /** How sign-in works on this server (AuthSettings:LoginSource). With i2k2 there is no change / forgot password here. */
  readonly options = signal<AuthOptions>({ loginSource: 'Database', canChangePassword: true });
  readonly usesI2k2 = computed(() => this.options().loginSource === 'CompanyApi');

  constructor() {
    this.api.onSessionExpired = () => {
      this.user.set(null);
      this.router.navigateByUrl('/login');
    };
  }

  /** Runs once at start-up (see app.config.ts). Never throws: a failed restore just means "signed out". */
  async restore(): Promise<void> {
    await Promise.all([this.loadOptions(), this.restoreSession()]);
  }

  private async restoreSession(): Promise<void> {
    try {
      this.user.set((await this.api.refreshSession())?.user ?? null);
    } catch {
      this.user.set(null);
    }
  }

  /** The server has answered (options() is its real setting, not the default). */
  private optionsLoaded = false;
  private optionsLoadedAt = 0;

  /**
   * Asks the server again when it gave no answer yet (e.g. the API was restarting when the page opened), so pages that
   * depend on it, like Add company with i2k2, are right without a page reload. Never throws.
   */
  /** Asks the server again after a minute: the Admin Panel can switch between Sage and i2k2 sign-in at any time. */
  async ensureOptions(): Promise<void> {
    if (!this.optionsLoaded || Date.now() - this.optionsLoadedAt > 60_000) await this.loadOptions();
  }

  /** Never throws: without an answer the page keeps the Sage (database) sign-in until it is asked again. */
  private async loadOptions(): Promise<void> {
    try {
      this.options.set(await this.api.get<AuthOptions>('/api/user/auth/options'));
      this.optionsLoaded = true;
      this.optionsLoadedAt = Date.now();
    } catch {
      /* keep the defaults */
    }
  }

  async login(username: string, password: string): Promise<CurrentUser> {
    const data = await this.api.post<LoginResponse>('/api/user/auth/login', { username, password });
    this.api.setAccessToken(data.accessToken);
    this.user.set(data.user);
    await this.ensureOptions();
    return data.user;
  }

  async logout(): Promise<void> {
    try {
      await this.api.post<null>('/api/user/auth/logout');
    } finally {
      this.api.setAccessToken(null);
      this.user.set(null);
    }
  }

  /** The server ends every session afterwards, so the user signs in again. */
  /** Emails a one-time reset link (same answer whether or not the email has an account). */
  forgotPassword(email: string): Promise<null> {
    return this.api.post<null>('/api/user/auth/forgot-password', { email });
  }

  /** From the emailed link. Every session ends, so the user signs in again. */
  resetPassword(token: string, newPassword: string, confirmPassword: string): Promise<null> {
    return this.api.post<null>('/api/user/auth/reset-password', { token, newPassword, confirmPassword });
  }

  async changePassword(currentPassword: string, newPassword: string, confirmPassword: string): Promise<void> {
    await this.api.post<null>('/api/user/auth/change-password', { currentPassword, newPassword, confirmPassword });
    this.api.setAccessToken(null);
    this.user.set(null);
  }
}
