import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter, Router } from '@angular/router';
import { fakeAuth } from './testing';
import { AuthService } from './auth.service';
import { authInterceptor, errorInterceptor } from './interceptors';

describe('HTTP interceptors', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  const snackBar = { open: vi.fn() };

  beforeEach(() => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth()));
    snackBar.open.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: MatSnackBar, useValue: snackBar },
      ],
    });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    controller.verify();
    localStorage.clear();
  });

  it('adds the bearer token to API calls', () => {
    http.get('/api/tickets').subscribe();
    const req = controller.expectOne('/api/tickets');
    expect(req.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    req.flush({});
  });

  it('does not send the token to other hosts', () => {
    http.get('https://example.com/data').subscribe();
    const req = controller.expectOne('https://example.com/data');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });

  it('signs the user out on 401', () => {
    http.get('/api/tickets').subscribe({ error: () => undefined });
    controller.expectOne('/api/tickets').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(AuthService).isLoggedIn()).toBe(false);
    expect(snackBar.open).toHaveBeenCalled();
  });

  it('shows the ProblemDetails message for server errors', () => {
    http.get('/api/tickets/1').subscribe({ error: () => undefined });
    controller
      .expectOne('/api/tickets/1')
      .flush(
        { title: 'Business rule violated', detail: 'Cannot move from Closed to Open.' },
        { status: 422, statusText: 'x' },
      );

    expect(snackBar.open).toHaveBeenCalledWith(
      'Cannot move from Closed to Open.',
      'Dismiss',
      expect.anything(),
    );
  });

  it('leaves 400 validation errors to the form', () => {
    http.post('/api/tickets', {}).subscribe({ error: () => undefined });
    controller
      .expectOne('/api/tickets')
      .flush({ errors: {} }, { status: 400, statusText: 'Bad Request' });
    expect(snackBar.open).not.toHaveBeenCalled();
  });
});
