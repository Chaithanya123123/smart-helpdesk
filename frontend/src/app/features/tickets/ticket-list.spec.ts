import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { PagedResult, TicketSummary } from '../../core/models';
import { fakeAuth } from '../../core/testing';
import { TicketList } from './ticket-list';

const page: PagedResult<TicketSummary> = {
  items: [
    {
      id: 42,
      title: 'VPN keeps dropping',
      status: 'InProgress',
      priority: 'High',
      category: 'Network',
      createdBy: { id: 1, displayName: 'Kiran' },
      assignedTo: { id: 2, displayName: 'Ravi' },
      createdAt: '2026-12-01T10:00:00Z',
      updatedAt: '2026-12-02T10:00:00Z',
      commentCount: 3,
    },
  ],
  page: 2,
  pageSize: 10,
  totalCount: 11,
  totalPages: 2,
};

describe('TicketList', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    localStorage.setItem('helpdesk.auth', JSON.stringify(fakeAuth('Agent')));
    await TestBed.configureTestingModule({
      imports: [TicketList],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'tickets', component: TicketList }]),
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => localStorage.clear());

  it('turns URL query params into the API request and renders rows', async () => {
    await TestBed.inject(Router).navigateByUrl('/tickets?status=InProgress&page=2');
    const fixture = TestBed.createComponent(TicketList);
    // Don't await whenStable() here: the pending request keeps the app unstable until flushed.
    fixture.detectChanges();
    TestBed.tick();

    const req = http.expectOne((r) => r.url === '/api/tickets');
    expect(req.request.params.get('status')).toBe('InProgress');
    expect(req.request.params.get('page')).toBe('2');
    expect(req.request.params.has('search')).toBe(false);
    req.flush(page);
    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('h1')?.textContent).toContain('Ticket queue');
    expect(el.textContent).toContain('VPN keeps dropping');
    expect(el.textContent).toContain('In progress');
  });
});
