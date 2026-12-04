import { DatePipe, DecimalPipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatMenuModule } from '@angular/material/menu';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import {
  DraftReply,
  SimilarTicket,
  TicketDetail as Ticket,
  TicketStatus,
  User,
} from '../../core/models';
import { Badge } from '../../shared/badge';
import { LabelPipe } from '../../shared/label.pipe';

@Component({
  selector: 'app-ticket-detail',
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    ReactiveFormsModule,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatMenuModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatCheckboxModule,
    MatProgressBarModule,
    Badge,
    LabelPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './ticket-detail.html',
  styleUrl: './ticket-detail.scss',
})
export class TicketDetail {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  readonly id = input.required<string>();

  protected readonly ticket = httpResource<Ticket>(() => `/api/tickets/${this.id()}`);
  /** Staff only: list of agents for the assign dropdown. */
  protected readonly staff = httpResource<User[]>(() =>
    this.auth.isStaff() ? '/api/users/staff' : undefined,
  );

  protected readonly busy = signal(false);
  protected readonly similar = signal<SimilarTicket[] | null>(null);
  protected readonly draft = signal<DraftReply | null>(null);
  protected readonly drafting = signal(false);

  protected readonly canEdit = computed(() => {
    const t = this.ticket.value();
    if (!t || t.status === 'Closed') return false;
    return this.auth.isStaff() || t.status === 'Open';
  });

  protected readonly commentForm = inject(FormBuilder).nonNullable.group({
    body: ['', [Validators.required, Validators.maxLength(4000)]],
    isInternal: [false],
  });

  changeStatus(status: TicketStatus): void {
    this.run(this.api.changeStatus(this.ticketId, status), `Status changed to ${status}`);
  }

  assign(agentId: number | null): void {
    this.run(
      this.api.assign(this.ticketId, agentId),
      agentId ? 'Ticket assigned' : 'Ticket unassigned',
    );
  }

  assignToMe(): void {
    const me = this.auth.user();
    if (me) this.assign(me.id);
  }

  addComment(): void {
    if (this.commentForm.invalid) return;
    const { body, isInternal } = this.commentForm.getRawValue();
    this.busy.set(true);
    this.api.addComment(this.ticketId, body, isInternal).subscribe({
      next: () => {
        this.commentForm.reset({ body: '', isInternal: false });
        this.draft.set(null);
        this.busy.set(false);
        this.ticket.reload();
      },
      error: () => this.busy.set(false),
    });
  }

  loadSimilar(): void {
    this.api.similar(this.ticketId).subscribe((items) => this.similar.set(items));
  }

  suggestReply(): void {
    this.drafting.set(true);
    this.api.suggestReply(this.ticketId).subscribe({
      next: (draft) => {
        this.draft.set(draft);
        this.commentForm.patchValue({ body: draft.text, isInternal: false });
        this.drafting.set(false);
      },
      error: () => this.drafting.set(false),
    });
  }

  remove(): void {
    if (!confirm(`Delete ticket #${this.id()}? This cannot be undone.`)) return;
    this.api.deleteTicket(this.ticketId).subscribe(() => {
      this.snackBar.open('Ticket deleted', undefined, { duration: 3000 });
      void this.router.navigate(['/tickets']);
    });
  }

  private get ticketId(): number {
    return Number(this.id());
  }

  private run(request: ReturnType<ApiService['changeStatus']>, message: string): void {
    this.busy.set(true);
    request.subscribe({
      next: (updated) => {
        this.ticket.set(updated);
        this.busy.set(false);
        this.snackBar.open(message, undefined, { duration: 2500 });
      },
      error: () => this.busy.set(false),
    });
  }
}
