import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatToolbarModule } from '@angular/material/toolbar';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-shell',
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    MatToolbarModule,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <mat-toolbar class="toolbar">
      <a routerLink="/tickets" class="brand"><mat-icon>support_agent</mat-icon> Smart Helpdesk</a>
      <nav>
        <a
          mat-button
          routerLink="/tickets"
          routerLinkActive="active"
          [routerLinkActiveOptions]="{ exact: true }"
          >Tickets</a
        >
        <a mat-button routerLink="/tickets/new" routerLinkActive="active">New ticket</a>
        @if (auth.isStaff()) {
          <a mat-button routerLink="/dashboard" routerLinkActive="active">Dashboard</a>
        }
        @if (auth.isAdmin()) {
          <a mat-button routerLink="/admin/users" routerLinkActive="active">Users</a>
        }
      </nav>
      <span class="spacer"></span>
      <button mat-button [matMenuTriggerFor]="menu" aria-label="Account menu">
        <mat-icon>account_circle</mat-icon>
        {{ auth.user()?.displayName }} <small>({{ auth.user()?.role }})</small>
      </button>
      <mat-menu #menu="matMenu">
        <button mat-menu-item (click)="auth.logout()"><mat-icon>logout</mat-icon> Sign out</button>
      </mat-menu>
    </mat-toolbar>
    <main class="content"><router-outlet /></main>
  `,
  styles: `
    .toolbar {
      position: sticky;
      top: 0;
      z-index: 10;
      gap: 8px;
      background: var(--mat-sys-primary);
      color: var(--mat-sys-on-primary);
    }
    .toolbar a,
    .toolbar button {
      color: inherit;
    }
    .brand {
      display: flex;
      align-items: center;
      gap: 6px;
      text-decoration: none;
      font-weight: 500;
      margin-right: 16px;
    }
    .active {
      background: rgb(255 255 255 / 0.15);
    }
    .spacer {
      flex: 1;
    }
    small {
      opacity: 0.8;
      margin-left: 4px;
    }
    .content {
      max-width: 1200px;
      margin: 0 auto;
      padding: 24px 16px;
    }
    @media (max-width: 720px) {
      nav {
        display: none;
      }
    }
  `,
})
export class Shell {
  protected readonly auth = inject(AuthService);
}
