import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { httpResource } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { applyServerErrors } from '../../core/form-errors';
import {
  CATEGORIES,
  PRIORITIES,
  TicketCategory,
  TicketDetail,
  TicketPriority,
  TriageSuggestion,
} from '../../core/models';
import { Badge } from '../../shared/badge';

/** Create and edit form. `id` comes from the route via withComponentInputBinding(). */
@Component({
  selector: 'app-ticket-form',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    Badge,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './ticket-form.html',
  styleUrl: './ticket-form.scss',
})
export class TicketForm {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);

  readonly id = input<string>();

  protected readonly categories = CATEGORIES;
  protected readonly priorities = PRIORITIES;
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly suggesting = signal(false);
  protected readonly suggestion = signal<TriageSuggestion | null>(null);

  protected readonly form = inject(FormBuilder).group({
    title: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(150)]],
    description: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(4000)]],
    category: [null as TicketCategory | null],
    priority: [null as TicketPriority | null],
  });

  /** Only loads when editing. */
  protected readonly existing = httpResource<TicketDetail>(() =>
    this.id() ? `/api/tickets/${this.id()}` : undefined,
  );

  constructor() {
    effect(() => {
      const ticket = this.existing.value();
      if (ticket) {
        this.form.patchValue(ticket);
      }
    });
  }

  suggest(): void {
    const { title, description } = this.form.getRawValue();
    if (!title && !description) {
      this.error.set('Write a title or description first, then ask for a suggestion.');
      return;
    }
    this.suggesting.set(true);
    this.error.set(null);
    this.api.triage(title ?? '', description ?? '').subscribe({
      next: (s) => {
        this.suggestion.set(s);
        this.suggesting.set(false);
      },
      error: () => this.suggesting.set(false),
    });
  }

  applySuggestion(): void {
    const s = this.suggestion();
    if (s) {
      this.form.patchValue({ category: s.category, priority: s.priority });
    }
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    const value = this.form.getRawValue();
    const input = {
      title: value.title ?? '',
      description: value.description ?? '',
      category: value.category,
      priority: value.priority,
    };
    const id = this.id();
    const request = id ? this.api.updateTicket(Number(id), input) : this.api.createTicket(input);

    request.subscribe({
      next: (ticket) => {
        this.snackBar.open(id ? 'Ticket updated' : `Ticket #${ticket.id} created`, undefined, {
          duration: 3000,
        });
        void this.router.navigate(['/tickets', ticket.id]);
      },
      error: (err: unknown) => {
        this.saving.set(false);
        this.error.set(applyServerErrors(this.form, err));
      },
    });
  }
}
