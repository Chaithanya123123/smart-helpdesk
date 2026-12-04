import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { fakeAuth } from '../../core/testing';
import { Login } from './login';

describe('Login page', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  function render() {
    const fixture = TestBed.createComponent(Login);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('does not call the API when the form is empty', async () => {
    const { fixture, el } = render();
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    await fixture.whenStable();

    http.expectNone('/api/auth/login');
    expect(el.textContent).toContain('Email is required');
  });

  it('fills the form from a demo account button and signs in', async () => {
    const { fixture, el } = render();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    const agentButton = [...el.querySelectorAll<HTMLButtonElement>('.demo button')].find((b) =>
      b.textContent?.includes('Agent'),
    )!;
    agentButton.click();
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();

    const req = http.expectOne('/api/auth/login');
    expect(req.request.body).toEqual({ email: 'agent@helpdesk.local', password: 'Passw0rd!' });
    req.flush(fakeAuth('Agent'));
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith('/tickets');
  });

  it('shows the server message when sign-in fails', async () => {
    const { fixture, el } = render();
    const input = (name: string, value: string) => {
      const field = el.querySelector<HTMLInputElement>(`input[formcontrolname=${name}]`)!;
      field.value = value;
      field.dispatchEvent(new Event('input'));
    };
    input('email', 'x@y.z');
    input('password', 'wrong');
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();

    http
      .expectOne('/api/auth/login')
      .flush({ detail: 'Invalid email or password.' }, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('Invalid email or password.');
  });
});
