import { Role } from './common.models';

export interface OutletRef {
  id: string;
  code: string;
  name: string;
}

export interface CurrentUser {
  id: string;
  userName: string;
  fullName: string;
  role: Role;
  /** Outlets this user may access. */
  outlets: OutletRef[];
}

export interface LoginRequest {
  userName: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  /** ISO-8601 timestamp after which the token is no longer accepted. */
  expiresAt: string;
  user: CurrentUser;
}
