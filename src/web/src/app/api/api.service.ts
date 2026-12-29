import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { forkJoin, map, Observable, Subject, tap } from 'rxjs';
import {
  ApplicationStatus,
  CandidateListItem,
  CandidateProfile,
  OpeningItem,
  Page,
  Recruiter,
  Refusal,
} from './types';

/** The server's refusal, or a generic message when the error has no contract body. */
export function toRefusal(error: unknown): Refusal {
  const body = error instanceof HttpErrorResponse ? error.error : null;
  if (body?.code && body.reason && body.fix) {
    return body as Refusal;
  }
  return { code: 'UNEXPECTED', reason: 'Something went wrong.', fix: 'Try again.' };
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  /** Emits after the sample data was reset, so pages can reload. */
  readonly dataReset = new Subject<void>();

  recruiters(): Observable<Recruiter[]> {
    return this.http.get<Recruiter[]>('/api/recruiters');
  }

  /** The first `pages` pages of candidates, as one list. */
  candidates(search: string, pages: number): Observable<Page<CandidateListItem>> {
    return this.firstPages<CandidateListItem>('/api/candidates', search, pages);
  }

  candidate(id: string): Observable<CandidateProfile> {
    return this.http.get<CandidateProfile>(this.candidateUrl(id));
  }

  /** The first `pages` pages of openings, as one list. */
  openings(candidateId: string, search: string, pages: number): Observable<Page<OpeningItem>> {
    return this.firstPages<OpeningItem>(
      `${this.candidateUrl(candidateId)}/openings`,
      search,
      pages,
    );
  }

  saveSummary(candidateId: string, summary: string, previousSummary: string) {
    return this.http.put<void>(`${this.candidateUrl(candidateId)}/summary`, {
      summary,
      previousSummary,
    });
  }

  add(candidateId: string, openingId: string) {
    return this.http.post<{ id: string }>(`${this.candidateUrl(candidateId)}/applications`, {
      openingId,
    });
  }

  present(applicationId: string) {
    return this.http.post<void>(`${this.applicationUrl(applicationId)}/present`, null);
  }

  withdraw(applicationId: string, expectedStatus: ApplicationStatus) {
    return this.http.post<void>(`${this.applicationUrl(applicationId)}/withdraw`, {
      expectedStatus,
    });
  }

  resetSampleData() {
    return this.http
      .post<void>('/api/sample-data/reset', null)
      .pipe(tap(() => this.dataReset.next()));
  }

  private firstPages<T>(url: string, search: string, pages: number): Observable<Page<T>> {
    const requests = Array.from({ length: pages }, (_, index) => {
      const params: Record<string, string | number> = { page: index + 1 };
      if (search) {
        params['search'] = search;
      }
      return this.http.get<Page<T>>(url, { params });
    });
    return forkJoin(requests).pipe(
      map((results) => ({
        items: results.flatMap((result) => result.items),
        total: results[results.length - 1].total,
      })),
    );
  }

  private candidateUrl(id: string): string {
    return `/api/candidates/${encodeURIComponent(id)}`;
  }

  private applicationUrl(id: string): string {
    return `/api/applications/${encodeURIComponent(id)}`;
  }
}
