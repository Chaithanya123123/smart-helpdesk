import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { fakeAuth } from './testing';

describe('AuthService', () => {
  let http: HttpTestingController;

  function setup(): AuthService {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    return TestBed.inject(AuthService);
  }

  beforeEach(() => localStorage.clear());
  afterEach(() => http.verify());

  it('stores the session after login and exposes it through signals', () => {
    const auth = setup();
    auth.login('a@b.c', 'secret').subscribe();

    const req = http.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    req.flush(fakeAuth('Agent'));

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.token()).toBe('jwt-token');
    expect(auth.isStaff()).toBe(true);
    expect(auth.isAdmin()).toBe(false);
    expect(localStorage.getItem('helpdesk.auth')).toContain('jwt-token');
  });

  it('restores a saved session on startup', () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth('Admin')));
    const auth = setup();
    expect(auth.user()?.displayName).toBe('Test User');
    expect(auth.isAdmin()).toBe(true);
  });

  it('ignores an expired saved session', () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth('Admin', -1000)));
    const auth = setup();
    expect(auth.isLoggedIn()).toBe(false);
  });

  it('clears the session and goes to /login on logout', () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth()));
    const auth = setup();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    auth.logout();

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.getItem('helpdesk.auth')).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});
