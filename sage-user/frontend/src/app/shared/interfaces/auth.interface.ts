/** Mirrors the User API's CurrentSalesUserResponse. */
export interface CurrentUser {
  id: string;
  username: string;
  email: string;
  firstName: string;
  lastName: string;
  role: 'SalesPerson' | 'SalesManager';
  /** True for a sales manager (they also see their team's sales). */
  isManager: boolean;
  /** The sales person's manager; null for a manager. */
  managerName: string | null;
  mustChangePassword: boolean;
  /** A sales person whose manager lets them ask for sales to be cancelled (managers cancel directly). */
  canRequestCancellation: boolean;
}

/** GET /api/user/auth/options: where the password is checked (the server's AuthSettings:LoginSource). */
export interface AuthOptions {
  /** 'Database' = Sage's own password; 'CompanyApi' = the i2k2 email and password. */
  loginSource: 'Database' | 'CompanyApi';
  /** False with i2k2: passwords are changed and reset in i2k2, not in Sage. */
  canChangePassword: boolean;
}

/** Body of POST /api/user/auth/login and /refresh-token. The refresh token is an HttpOnly cookie, not in the body. */
export interface LoginResponse {
  accessToken: string;
  expiresIn: number;
  user: CurrentUser;
}
