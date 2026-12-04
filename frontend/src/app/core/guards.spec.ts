import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { fakeAuth } from './testing';
import { authGuard, guestGuard, roleGuard } from './guards';

describe('route guards', () => {
  const route = {} as ActivatedRouteSnapshot;
  const state = { url: '/tickets/5' } as RouterStateSnapshot;

  function run(guard: typeof authGuard) {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideRouter([])] });
    return TestBed.runInInjectionContext(() => guard(route, state));
  }

  afterEach(() => localStorage.clear());

  it('authGuard sends anonymous users to login with a return url', () => {
    const result = run(authGuard) as UrlTree;
    expect(result.toString()).toBe('/login?returnUrl=%2Ftickets%2F5');
  });

  it('authGuard lets signed-in users through', () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth('Customer')));
    expect(run(authGuard)).toBe(true);
  });

  it('guestGuard redirects signed-in users away from login', () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth('Customer')));
    expect((run(guestGuard) as UrlTree).toString()).toBe('/tickets');
  });

  it('roleGuard only allows the listed roles', () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth('Customer')));
    expect((run(roleGuard('Agent', 'Admin')) as UrlTree).toString()).toBe('/tickets');
  });

  it('roleGuard allows a matching role', () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth('Admin')));
    expect(run(roleGuard('Admin'))).toBe(true);
  });
});
