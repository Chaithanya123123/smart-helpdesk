import { AuthResponse, UserRole } from './models';

/** Test helper: a session that expires `expiresInMs` from now. */
export function fakeAuth(role: UserRole = 'Agent', expiresInMs = 60_000): AuthResponse {
  return {
    token: 'jwt-token',
    expiresAt: new Date(Date.now() + expiresInMs).toISOString(),
    user: { id: 7, email: 'a@b.c', displayName: 'Test User', role },
  };
}
