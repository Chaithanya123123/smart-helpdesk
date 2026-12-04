export type UserRole = 'Customer' | 'Agent' | 'Admin';
export type TicketStatus = 'Open' | 'InProgress' | 'Resolved' | 'Closed';
export type TicketPriority = 'Low' | 'Medium' | 'High' | 'Critical';
export type TicketCategory = 'Other' | 'Hardware' | 'Software' | 'Network' | 'Access' | 'Billing';

export const STATUSES: TicketStatus[] = ['Open', 'InProgress', 'Resolved', 'Closed'];
export const PRIORITIES: TicketPriority[] = ['Low', 'Medium', 'High', 'Critical'];
export const CATEGORIES: TicketCategory[] = [
  'Hardware',
  'Software',
  'Network',
  'Access',
  'Billing',
  'Other',
];

export interface User {
  id: number;
  email: string;
  displayName: string;
  role: UserRole;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: User;
}

export interface Person {
  id: number;
  displayName: string;
}

export interface TicketSummary {
  id: number;
  title: string;
  status: TicketStatus;
  priority: TicketPriority;
  category: TicketCategory;
  createdBy: Person;
  assignedTo: Person | null;
  createdAt: string;
  updatedAt: string;
  commentCount: number;
}

export interface Comment {
  id: number;
  author: Person;
  body: string;
  isInternal: boolean;
  createdAt: string;
}

export interface TicketDetail extends Omit<TicketSummary, 'commentCount'> {
  description: string;
  aiSummary: string | null;
  aiTriaged: boolean;
  resolvedAt: string | null;
  comments: Comment[];
  allowedNextStatuses: TicketStatus[];
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface TicketQuery {
  search?: string;
  status?: TicketStatus | '';
  priority?: TicketPriority | '';
  category?: TicketCategory | '';
  mine?: boolean;
  sortBy?: string;
  descending?: boolean;
  page: number;
  pageSize: number;
}

export interface TicketInput {
  title: string;
  description: string;
  category: TicketCategory | null;
  priority: TicketPriority | null;
}

export interface TriageSuggestion {
  category: TicketCategory;
  priority: TicketPriority;
  summary: string;
  source: string;
}

export interface DraftReply {
  text: string;
  source: string;
}

export interface SimilarTicket {
  id: number;
  title: string;
  status: TicketStatus;
  score: number;
}

export interface CountItem {
  key: string;
  count: number;
}

export interface DashboardStats {
  total: number;
  openCount: number;
  unassignedCount: number;
  criticalOpenCount: number;
  assignedToMe: number;
  byStatus: CountItem[];
  byPriority: CountItem[];
  byCategory: CountItem[];
}

/** RFC 9457 problem details returned by the API for every error. */
export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}
