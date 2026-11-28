import { HttpClient, HttpHeaders } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface CairoTimeInput { localDateTime: string; offset: string | null; }
export interface CairoResolvedTime { localDateTime: string; offset: string; }

export interface DraftWrite {
  title: string;
  start: CairoTimeInput;
  end: CairoTimeInput;
  location: string;
  notes: string | null;
}

export interface DraftUpdate extends DraftWrite { version: string; }

export interface DraftProposal {
  status: 'ready' | 'needs_review' | 'unsupported';
  title: string | null;
  location: string | null;
  start: CairoTimeInput | null;
  end: CairoTimeInput | null;
  notes: string | null;
  resolvedDate: string | null;
  clarifications: { field: string; code: string; message: string }[];
  allowedOffsets: Record<string, string[]>;
}

export interface DraftProposalResponse {
  correlationId: string;
  proposal: DraftProposal;
}

export interface DraftEvent {
  id: string;
  title: string;
  start: CairoResolvedTime;
  end: CairoResolvedTime;
  startDateTimeUtc: string;
  endDateTimeUtc: string;
  location: string;
  notes: string | null;
  status: 'Draft' | 'Published';
  version: string;
}

export interface DraftSummary {
  id: string;
  title: string;
  start: CairoResolvedTime;
  location: string;
  status: 'Draft' | 'Published';
}

export interface DraftList { items: DraftSummary[]; page: number; pageSize: number; }

export interface ActiveChiefLeaderSummary {
  userId: string;
  userName: string;
  assignmentId: string;
}

export interface PublishedEvent {
  id: string;
  title: string;
  startDateTime: string;
  endDateTime: string;
  location: string;
  notes: string | null;
  status: 'Published';
  activeChiefLeader: ActiveChiefLeaderSummary;
  version: string;
  publishedAt: string;
}

@Injectable({ providedIn: 'root' })
export class DraftEventsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/events/drafts';

  listDrafts(page = 1, pageSize = 20): Observable<DraftList> {
    return this.http.get<DraftList>(this.baseUrl, { params: { page, pageSize } });
  }

  getDraft(id: string): Observable<DraftEvent> {
    return this.http.get<DraftEvent>(`${this.baseUrl}/${id}`);
  }

  copilotAvailability(): Observable<{ enabled: boolean }> {
    return this.http.get<{ enabled: boolean }>('/api/events/draft-copilot/availability');
  }

  proposeDraft(description: string): Observable<DraftProposalResponse> {
    return this.http.post<DraftProposalResponse>('/api/events/draft-copilot/proposal', { description });
  }

  createDraft(input: DraftWrite, key: string, proposalId?: string): Observable<DraftEvent> {
    let headers = new HttpHeaders({ 'Idempotency-Key': key });
    if (proposalId) {
      headers = headers.set('X-Draft-Proposal', proposalId).set('X-Correlation-ID', proposalId);
    }
    return this.http.post<DraftEvent>(this.baseUrl, input, {
      headers,
    });
  }

  updateDraft(id: string, input: DraftUpdate): Observable<DraftEvent> {
    return this.http.put<DraftEvent>(`${this.baseUrl}/${id}`, input);
  }

  publishDraftEvent(id: string, version: string): Observable<PublishedEvent> {
    return this.http.post<PublishedEvent>(`${this.baseUrl}/${id}/publish`, null, {
      headers: new HttpHeaders({ 'If-Match': version }),
    });
  }
}
