import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';
import { CountItem, DashboardStats } from '../../core/models';
import { LabelPipe } from '../../shared/label.pipe';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, MatCardModule, MatIconModule, MatProgressBarModule, LabelPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Dashboard</h1>
    @if (stats.isLoading()) {
      <mat-progress-bar mode="indeterminate" />
    }
    @if (stats.value(); as s) {
      <section class="tiles">
        <a class="tile" routerLink="/tickets">
          <span class="num">{{ s.openCount }}</span><span>Active tickets</span>
        </a>
        <a class="tile warn" routerLink="/tickets" [queryParams]="{ priority: 'Critical' }">
          <span class="num">{{ s.criticalOpenCount }}</span><span>Critical &amp; active</span>
        </a>
        <a class="tile" routerLink="/tickets" [queryParams]="{ status: 'Open' }">
          <span class="num">{{ s.unassignedCount }}</span><span>Unassigned</span>
        </a>
        <a class="tile" routerLink="/tickets" [queryParams]="{ mine: true }">
          <span class="num">{{ s.assignedToMe }}</span><span>Assigned to me</span>
        </a>
      </section>

      <section class="charts">
        @for (chart of charts(s); track chart.title) {
          <mat-card appearance="outlined">
            <mat-card-header
              ><mat-card-title>{{ chart.title }}</mat-card-title></mat-card-header
            >
            <mat-card-content>
              @for (item of chart.items; track item.key) {
                <div class="bar-row">
                  <span class="label">{{ item.key | label }}</span>
                  <div class="bar-track">
                    <div class="bar" [style.width.%]="percent(item, chart.items)"></div>
                  </div>
                  <span class="count">{{ item.count }}</span>
                </div>
              }
            </mat-card-content>
          </mat-card>
        }
      </section>
    }
  `,
  styles: `
    h1 {
      font: var(--mat-sys-headline-small);
    }
    .tiles {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 16px;
    }
    .tile {
      display: flex;
      flex-direction: column;
      padding: 20px;
      border-radius: 16px;
      text-decoration: none;
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }
    .tile.warn {
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
    }
    .num {
      font: var(--mat-sys-display-small);
    }
    .charts {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
      gap: 16px;
      margin-top: 24px;
    }
    .bar-row {
      display: grid;
      grid-template-columns: 90px 1fr 32px;
      align-items: center;
      gap: 8px;
      margin: 10px 0;
    }
    .bar-track {
      height: 10px;
      border-radius: 5px;
      background: var(--mat-sys-surface-container-high);
    }
    .bar {
      height: 100%;
      border-radius: 5px;
      background: var(--mat-sys-primary);
      min-width: 2px;
    }
    .count {
      text-align: right;
    }
  `,
})
export class Dashboard {
  protected readonly stats = httpResource<DashboardStats>(() => '/api/dashboard');

  protected charts(s: DashboardStats) {
    return [
      { title: 'All tickets by status', items: s.byStatus },
      { title: 'Active by priority', items: s.byPriority },
      { title: 'Active by category', items: s.byCategory },
    ];
  }

  protected percent(item: CountItem, all: CountItem[]): number {
    const max = Math.max(...all.map((i) => i.count), 1);
    return (item.count / max) * 100;
  }
}
