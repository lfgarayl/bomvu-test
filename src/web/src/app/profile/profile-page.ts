import { Component, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, EMPTY, Observable, startWith, Subject, switchMap } from 'rxjs';
import { ApiService, toRefusal } from '../api/api.service';
import { ApplicationItem, CandidateProfile, OpeningItem, Page, Refusal } from '../api/types';
import { ApplicationList } from './application-list';
import { OpeningList } from './opening-list';
import { SummaryEditor } from './summary-editor';

type Message = { kind: 'success'; text: string } | { kind: 'error'; refusal: Refusal };

/** Owns the profile data and reloads it after every action; the sections only show it. */
@Component({
  selector: 'app-profile-page',
  imports: [RouterLink, ApplicationList, OpeningList, SummaryEditor],
  templateUrl: './profile-page.html',
})
export class ProfilePage {
  private readonly api = inject(ApiService);

  /** Bound from the route. */
  readonly id = input.required<string>();

  protected readonly profile = signal<CandidateProfile | null>(null);
  protected readonly openings = signal<Page<OpeningItem> | null>(null);
  protected readonly notFound = signal<Refusal | null>(null);
  protected readonly profileError = signal<Refusal | null>(null);
  protected readonly openingsError = signal<Refusal | null>(null);
  protected readonly message = signal<Message | null>(null);

  private readonly acting = signal(false);
  private readonly refreshingProfile = signal(false);
  private readonly refreshingOpenings = signal(false);
  protected readonly busy = computed(
    () => this.acting() || this.refreshingProfile() || this.refreshingOpenings(),
  );

  private readonly profileRequests = new Subject<void>();
  private readonly openingRequests = new Subject<void>();
  private search = '';
  private pages = 1;

  constructor() {
    const id$ = toObservable(this.id);

    // switchMap drops the answers of older requests and of a previous candidate.
    id$
      .pipe(
        switchMap((id) => {
          this.profile.set(null);
          this.notFound.set(null);
          this.message.set(null);
          return this.profileRequests.pipe(
            startWith(undefined),
            switchMap(() => this.loadProfile(id)),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((profile) => {
        this.profile.set(profile);
        this.notFound.set(null);
        this.profileError.set(null);
        this.refreshingProfile.set(false);
      });

    id$
      .pipe(
        switchMap((id) => {
          this.openings.set(null);
          this.search = '';
          this.pages = 1;
          return this.openingRequests.pipe(
            startWith(undefined),
            switchMap(() => this.loadOpenings(id)),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((openings) => {
        this.openings.set(openings);
        this.openingsError.set(null);
        this.refreshingOpenings.set(false);
      });

    this.api.dataReset.pipe(takeUntilDestroyed()).subscribe(() => {
      this.message.set(null);
      this.reload();
    });
  }

  protected reload(): void {
    this.refreshingProfile.set(true);
    this.refreshingOpenings.set(true);
    this.profileRequests.next();
    this.openingRequests.next();
  }

  protected searchOpenings(search: string): void {
    this.search = search;
    this.pages = 1;
    this.openingRequests.next();
  }

  protected loadMoreOpenings(): void {
    this.pages++;
    this.openingRequests.next();
  }

  protected add(opening: OpeningItem): void {
    this.act(this.api.add(this.id(), opening.id), `Added to ${opening.title} as a draft.`);
  }

  protected present(application: ApplicationItem): void {
    this.act(this.api.present(application.id), `Presented for ${application.openingTitle}.`);
  }

  protected withdraw(application: ApplicationItem): void {
    this.act(
      this.api.withdraw(application.id, application.status),
      `Withdrawn from ${application.openingTitle}.`,
    );
  }

  protected summarySaved(summary: string): void {
    // Shown at once; the reload then brings what it changes elsewhere
    this.profile.update((profile) => profile && { ...profile, summary });
    this.message.set({ kind: 'success', text: 'Summary saved.' });
    this.reload();
  }

  /** The editor shows why the save was refused; the page only has to reload. */
  protected summaryRefused(): void {
    this.message.set(null);
    this.reload();
  }

  private act(request: Observable<unknown>, success: string): void {
    if (this.busy()) {
      return;
    }
    this.acting.set(true);
    this.message.set(null);
    const done = (message: Message) => {
      this.message.set(message);
      this.reload();
      this.acting.set(false);
    };
    // Not tied to the page's lifetime: leaving must not cancel a change.
    request.subscribe({
      next: () => done({ kind: 'success', text: success }),
      error: (error) => done({ kind: 'error', refusal: toRefusal(error) }),
    });
  }

  private loadProfile(id: string): Observable<CandidateProfile> {
    return this.api.candidate(id).pipe(
      catchError((error) => {
        const refusal = toRefusal(error);
        if (refusal.code === 'CANDIDATE_NOT_FOUND') {
          this.notFound.set(refusal);
        } else {
          this.profileError.set(refusal);
        }
        this.refreshingProfile.set(false);
        return EMPTY;
      }),
    );
  }

  private loadOpenings(id: string): Observable<Page<OpeningItem>> {
    return this.api.openings(id, this.search, this.pages).pipe(
      catchError((error) => {
        this.openingsError.set(toRefusal(error));
        this.refreshingOpenings.set(false);
        return EMPTY;
      }),
    );
  }
}
