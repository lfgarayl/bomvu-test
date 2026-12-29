import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ApplicationItem, CandidateProfile, OpeningItem } from '../api/types';
import { recruiterInterceptor } from '../recruiter/recruiter.interceptor';
import { RecruiterService } from '../recruiter/recruiter.service';
import { ProfilePage } from './profile-page';

const PROFILE = '/api/candidates/c1';
const OPENINGS = '/api/candidates/c1/openings?page=1';

const support: OpeningItem = {
  id: 'o1',
  title: 'Customer Support Agent',
  clientName: 'Example Dental',
  addBlock: null,
};

function application(changes: Partial<ApplicationItem> = {}): ApplicationItem {
  return {
    id: 'a1',
    openingTitle: 'Customer Support Agent',
    clientName: 'Example Dental',
    status: 'draft',
    changedBy: null,
    presentBlock: null,
    ...changes,
  };
}

function profile(changes: Partial<CandidateProfile> = {}): CandidateProfile {
  return {
    id: 'c1',
    name: 'Lucia Ferro',
    role: 'Support',
    summary: 'Old summary',
    applications: [],
    ...changes,
  };
}

describe('ProfilePage', () => {
  let fixture: ComponentFixture<ProfilePage>;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([recruiterInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(RecruiterService).selectedId.set('r2');
  });

  afterEach(() => {
    http.verify();
    vi.restoreAllMocks();
  });

  const element = () => fixture.nativeElement as HTMLElement;
  const textarea = () => element().querySelector('textarea')!;

  function button(name: string): HTMLButtonElement | undefined {
    return Array.from(element().querySelectorAll('button')).find(
      (b) => (b.getAttribute('aria-label') ?? b.textContent!.trim()) === name,
    );
  }

  function click(name: string): void {
    button(name)!.click();
    fixture.detectChanges();
  }

  function answer(candidate: CandidateProfile, openings: OpeningItem[] = [support]): void {
    http.expectOne(PROFILE).flush(candidate);
    http.expectOne(OPENINGS).flush({ items: openings, total: openings.length });
    fixture.detectChanges();
  }

  function open(candidate = profile(), openings?: OpeningItem[]): void {
    fixture = TestBed.createComponent(ProfilePage);
    document.body.appendChild(fixture.nativeElement);
    fixture.componentRef.setInput('id', 'c1');
    fixture.detectChanges();
    answer(candidate, openings);
  }

  function type(text: string): void {
    textarea().value = text;
    textarea().dispatchEvent(new Event('input'));
  }

  it('Case 1 - clicks: one click adds the draft and the profile refreshes', () => {
    open();

    click('Add to Customer Support Agent');
    expect(button('Add to Customer Support Agent')!.disabled).toBe(true);
    const post = http.expectOne(`${PROFILE}/applications`);
    expect(post.request.body).toEqual({ openingId: 'o1' });
    expect(post.request.headers.get('X-Recruiter-Id')).toBe('r2');
    post.flush({ id: 'a1' });
    answer(profile({ applications: [application()] }));

    expect(element().textContent).toContain('Status: draft');
    expect(element().querySelector('[role="status"]')!.textContent).toContain(
      'Added to Customer Support Agent',
    );
  });

  it('A blocked opening shows the reason and fix, and no Add button', () => {
    open(profile(), [
      {
        ...support,
        addBlock: { code: 'OPENING_CLOSED', reason: 'It is closed.', fix: 'Choose another.' },
      },
    ]);

    expect(element().textContent).toContain('It is closed. Choose another.');
    expect(button('Add to Customer Support Agent')).toBeUndefined();
  });

  it('A refusal is shown as an alert and the profile refreshes', () => {
    open();

    click('Add to Customer Support Agent');
    http
      .expectOne(`${PROFILE}/applications`)
      .flush(
        { code: 'ALREADY_ACTIVE', reason: 'Already a draft.', fix: 'Use it.' },
        { status: 409, statusText: 'Conflict' },
      );
    answer(profile({ applications: [application()] }));

    expect(element().querySelector('[role="alert"]')!.textContent).toContain(
      'Already a draft. Use it.',
    );
  });

  it('Case 4 - taken to the summary: the editor opens with the cursor in it', async () => {
    const block = {
      code: 'SUMMARY_REQUIRED',
      reason: 'Naledi has no summary.',
      fix: 'Write one.',
    };
    open(profile({ summary: '', applications: [application({ presentBlock: block })] }));
    expect(element().textContent).toContain('Naledi has no summary. Write one.');
    expect(button('Present for Customer Support Agent')).toBeUndefined();

    click('Write summary to present for Customer Support Agent');
    await fixture.whenStable();

    expect(document.activeElement).toBe(textarea());
  });

  it('Refresh while editing: the text and the starting summary are kept', () => {
    open();
    click('Edit summary');
    type('My text');

    click('Add to Customer Support Agent');
    http.expectOne(`${PROFILE}/applications`).flush({ id: 'a1' });
    answer(profile({ summary: 'Saved by someone else' }));

    expect(textarea().value).toBe('My text');
    click('Save summary');
    const put = http.expectOne(`${PROFILE}/summary`);
    expect(put.request.body).toEqual({ summary: 'My text', previousSummary: 'Old summary' });
    put.flush(null);
    fixture.detectChanges();
    expect(element().querySelector('.summary')!.textContent).toBe('My text');
    answer(profile({ summary: 'My text' }));
  });

  it('Second save is warned: the text is kept and the next save starts from the current one', () => {
    open();
    click('Edit summary');
    type('Omar text');
    click('Save summary');
    http.expectOne(`${PROFILE}/summary`).flush(
      {
        code: 'SUMMARY_CHANGED',
        reason: 'Another recruiter changed this summary.',
        fix: 'Read the new summary.',
        currentSummary: 'Dana text',
      },
      { status: 409, statusText: 'Conflict' },
    );
    answer(profile({ summary: 'Dana text' }));

    const alert = element().querySelector('[role="alert"]')!.textContent;
    expect(alert).toContain('Another recruiter changed this summary. Read the new summary.');
    expect(alert).toContain('Dana text');
    expect(textarea().value).toBe('Omar text');

    click('Save summary');
    const put = http.expectOne(`${PROFILE}/summary`);
    expect(put.request.body).toEqual({ summary: 'Omar text', previousSummary: 'Dana text' });
    put.flush(null);
    answer(profile({ summary: 'Omar text' }));
  });

  it('Confirm withdrawing a presented application: cancel changes nothing', () => {
    open(profile({ applications: [application({ status: 'presented' })] }));
    const confirm = vi.spyOn(window, 'confirm').mockReturnValue(false);

    click('Withdraw from Customer Support Agent');

    expect(confirm).toHaveBeenCalled();
    http.expectNone('/api/applications/a1/withdraw');
  });

  it('Withdraw a draft: no confirmation, and the shown status is sent', () => {
    open(profile({ applications: [application()] }));
    const confirm = vi.spyOn(window, 'confirm');

    click('Withdraw from Customer Support Agent');

    expect(confirm).not.toHaveBeenCalled();
    const post = http.expectOne('/api/applications/a1/withdraw');
    expect(post.request.body).toEqual({ expectedStatus: 'draft' });
    post.flush(null);
    answer(profile({ applications: [application({ status: 'withdrawn' })] }));
    expect(button('Withdraw from Customer Support Agent')).toBeUndefined();
  });
});
