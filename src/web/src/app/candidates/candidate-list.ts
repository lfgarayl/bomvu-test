import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, debounceTime, distinctUntilChanged, EMPTY, Subject, switchMap } from 'rxjs';
import { ApiService, toRefusal } from '../api/api.service';
import { CandidateListItem, Page, Refusal } from '../api/types';

@Component({
  selector: 'app-candidate-list',
  imports: [RouterLink],
  templateUrl: './candidate-list.html',
})
export class CandidateList {
  private readonly api = inject(ApiService);

  protected readonly result = signal<Page<CandidateListItem> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<Refusal | null>(null);

  protected readonly typed = new Subject<string>();
  private readonly requests = new Subject<void>();
  private search = '';
  private pages = 1;

  constructor() {
    // switchMap drops the answer of an older request, so it can't overwrite a newer one.
    this.requests
      .pipe(
        switchMap(() =>
          this.api.candidates(this.search, this.pages).pipe(
            catchError((error) => {
              this.error.set(toRefusal(error));
              this.loading.set(false);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.result.set(result);
        this.loading.set(false);
      });

    this.typed
      .pipe(debounceTime(250), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((search) => {
        this.search = search;
        this.pages = 1;
        this.load();
      });

    this.api.dataReset.pipe(takeUntilDestroyed()).subscribe(() => this.load());

    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.requests.next();
  }

  protected loadMore(): void {
    this.pages++;
    this.load();
  }
}
