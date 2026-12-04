import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTableModule } from '@angular/material/table';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { User, UserRole } from '../../core/models';

@Component({
  selector: 'app-users',
  imports: [MatTableModule, MatSelectModule, MatProgressBarModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Users</h1>
    <p class="muted">Promote customers to agents, or agents to admins.</p>
    @if (users.isLoading()) {
      <mat-progress-bar mode="indeterminate" />
    }
    <table mat-table [dataSource]="users.value() ?? []" class="table">
      <ng-container matColumnDef="name">
        <th mat-header-cell *matHeaderCellDef>Name</th>
        <td mat-cell *matCellDef="let u">{{ u.displayName }}</td>
      </ng-container>
      <ng-container matColumnDef="email">
        <th mat-header-cell *matHeaderCellDef>Email</th>
        <td mat-cell *matCellDef="let u">{{ u.email }}</td>
      </ng-container>
      <ng-container matColumnDef="role">
        <th mat-header-cell *matHeaderCellDef>Role</th>
        <td mat-cell *matCellDef="let u">
          <mat-select
            [value]="u.role"
            [disabled]="u.id === auth.user()?.id"
            (selectionChange)="changeRole(u, $event.value)"
            [attr.aria-label]="'Role for ' + u.displayName"
            class="role"
          >
            @for (r of roles; track r) {
              <mat-option [value]="r">{{ r }}</mat-option>
            }
          </mat-select>
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns"></tr>
    </table>
  `,
  styles: `
    h1 {
      font: var(--mat-sys-headline-small);
      margin-bottom: 0;
    }
    .muted {
      color: var(--mat-sys-on-surface-variant);
    }
    .table {
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: 12px;
      overflow: hidden;
    }
    .role {
      width: 140px;
    }
  `,
})
export class Users {
  private readonly api = inject(ApiService);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  protected readonly roles: UserRole[] = ['Customer', 'Agent', 'Admin'];
  protected readonly columns = ['name', 'email', 'role'];
  protected readonly users = httpResource<User[]>(() => '/api/users');

  changeRole(user: User, role: UserRole): void {
    this.api.changeRole(user.id, role).subscribe({
      next: () => {
        this.snackBar.open(`${user.displayName} is now ${role}`, undefined, { duration: 2500 });
        this.users.reload();
      },
      error: () => this.users.reload(),
    });
  }
}
