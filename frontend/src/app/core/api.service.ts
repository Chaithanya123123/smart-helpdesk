import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import {
  Comment,
  DraftReply,
  SimilarTicket,
  TicketDetail,
  TicketInput,
  TicketStatus,
  TriageSuggestion,
  User,
  UserRole,
} from './models';

/** Commands (writes) against the API. Reads that drive the UI use httpResource in components. */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  createTicket(input: TicketInput): Observable<TicketDetail> {
    return this.http.post<TicketDetail>('/api/tickets', input);
  }

  updateTicket(id: number, input: TicketInput): Observable<TicketDetail> {
    return this.http.put<TicketDetail>(`/api/tickets/${id}`, input);
  }

  changeStatus(id: number, status: TicketStatus): Observable<TicketDetail> {
    return this.http.patch<TicketDetail>(`/api/tickets/${id}/status`, { status });
  }

  assign(id: number, agentId: number | null): Observable<TicketDetail> {
    return this.http.patch<TicketDetail>(`/api/tickets/${id}/assign`, { agentId });
  }

  addComment(id: number, body: string, isInternal: boolean): Observable<Comment> {
    return this.http.post<Comment>(`/api/tickets/${id}/comments`, { body, isInternal });
  }

  deleteTicket(id: number): Observable<void> {
    return this.http.delete<void>(`/api/tickets/${id}`);
  }

  similar(id: number): Observable<SimilarTicket[]> {
    return this.http.get<SimilarTicket[]>(`/api/tickets/${id}/similar`);
  }

  suggestReply(id: number): Observable<DraftReply> {
    return this.http.post<DraftReply>(`/api/tickets/${id}/suggest-reply`, {});
  }

  triage(title: string, description: string): Observable<TriageSuggestion> {
    return this.http.post<TriageSuggestion>('/api/ai/triage', { title, description });
  }

  staff(): Observable<User[]> {
    return this.http.get<User[]>('/api/users/staff');
  }

  changeRole(id: number, role: UserRole): Observable<User> {
    return this.http.patch<User>(`/api/users/${id}/role`, { role });
  }
}

/** Drops empty values so the URL stays clean: ?status=Open&page=2 */
export function toParams(query: object): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== '' && value !== null && value !== undefined && value !== false) {
      params = params.set(key, String(value));
    }
  }
  return params;
}
