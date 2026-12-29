import { inject, Injectable, signal } from '@angular/core';
import { ApiService } from '../api/api.service';
import { Recruiter } from '../api/types';

export const RECRUITER_KEY = 'bomvu.recruiterId';

@Injectable({ providedIn: 'root' })
export class RecruiterService {
  private readonly api = inject(ApiService);

  readonly recruiters = signal<Recruiter[]>([]);
  readonly selectedId = signal<string | null>(null);
  readonly failed = signal(false);

  load(): void {
    this.api.recruiters().subscribe({
      next: (recruiters) => {
        const stored = localStorage.getItem(RECRUITER_KEY);
        const selected = recruiters.find((r) => r.id === stored) ?? recruiters[0];
        this.recruiters.set(recruiters);
        this.selectedId.set(selected?.id ?? null);
        this.failed.set(false);
      },
      error: () => this.failed.set(true),
    });
  }

  select(id: string): void {
    this.selectedId.set(id);
    localStorage.setItem(RECRUITER_KEY, id);
  }
}
