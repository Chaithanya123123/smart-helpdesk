import { httpResource } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { toParams } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import {
  CATEGORIES,
  PagedResult,
  PRIORITIES,
  STATUSES,
  TicketQuery,
  TicketSummary,
} from '../../core/models';
import { Badge } from '../../shared/badge';
import { LabelPipe } from '../../shared/label.pipe';

/**
 * The URL query string is the single source of truth for filters, sort and page,
 * so every view is bookmarkable and the back button works. httpResource re-fetches
 * automatically whenever the query signal changes.
 */
@Component({
  selector: 'app-ticket-list',
  imports: [
    DatePipe,
    RouterLink,
    ReactiveFormsModule,
    MatTableModule,
    MatPaginatorModule,
    MatSortModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatIconModule,
    MatButtonModule,
    MatButtonToggleModule,
    MatProgressBarModule,
    Badge,
    LabelPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './ticket-list.html',
  styleUrl: './ticket-list.scss',
})
export class TicketList {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);

  protected readonly statuses = STATUSES;
  protected readonly priorities = PRIORITIES;
  protected readonly categories = CATEGORIES;
  protected readonly columns = [
    'id',
    'title',
    'status',
    'priority',
    'category',
    'assignedTo',
    'updatedAt',
  ];

  private readonly params = toSignal(this.route.queryParamMap, { requireSync: true });

  protected readonly query = computed<TicketQuery>(() => {
    const p = this.params();
    return {
      search: p.get('search') ?? '',
      status: (p.get('status') ?? '') as TicketQuery['status'],
      priority: (p.get('priority') ?? '') as TicketQuery['priority'],
      category: (p.get('category') ?? '') as TicketQuery['category'],
      mine: p.get('mine') === 'true',
      sortBy: p.get('sortBy') ?? 'updatedAt',
      descending: p.get('descending') !== 'false',
      page: Number(p.get('page') ?? 1),
      pageSize: Number(p.get('pageSize') ?? 10),
    };
  });

  protected readonly tickets = httpResource<PagedResult<TicketSummary>>(() => ({
    url: '/api/tickets',
    params: toParams(this.query()),
  }));

  protected readonly searchControl = new FormControl(this.query().search ?? '', {
    nonNullable: true,
  });

  constructor() {
    this.searchControl.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe((search) => this.update({ search, page: 1 }));
  }

  update(changes: Partial<TicketQuery>): void {
    const next = { ...this.query(), ...changes };
    void this.router.navigate([], { queryParams: toQueryParams(next), replaceUrl: true });
  }

  onPage(event: PageEvent): void {
    this.update({ page: event.pageIndex + 1, pageSize: event.pageSize });
  }

  onSort(sort: Sort): void {
    this.update({
      sortBy: sort.direction ? sort.active : 'updatedAt',
      descending: sort.direction !== 'asc',
      page: 1,
    });
  }

  clearFilters(): void {
    this.searchControl.setValue('', { emitEvent: false });
    void this.router.navigate([], { queryParams: {} });
  }
}

function toQueryParams(q: TicketQuery): Record<string, string | number | boolean | null> {
  return {
    search: q.search || null,
    status: q.status || null,
    priority: q.priority || null,
    category: q.category || null,
    mine: q.mine || null,
    sortBy: q.sortBy === 'updatedAt' ? null : (q.sortBy ?? null),
    descending: q.descending ? null : false,
    page: q.page === 1 ? null : q.page,
    pageSize: q.pageSize === 10 ? null : q.pageSize,
  };
}
