# Add a candidate to an opening from their profile

## Why

Adding a candidate to an opening takes about ten clicks, and when it isn't possible the screen doesn't say why.

## What Changes

- Candidate list with search, and a profile page.
- From the profile, every opening shows **Add**, or the reason it is blocked and what to do about it.
- Applications on the profile can be presented or withdrawn.
- The summary can be edited.
- The server enforces the six rules, also when two recruiters act at once.
- Sample data loads on first start and can be reset.

**Out of scope:** login, and creating or editing candidates, clients and openings (except the candidate's summary).

## Capabilities

### New Capabilities
- `applications`: add, present and withdraw, including simultaneous actions
- `opening-eligibility`: whether a candidate can be added to each opening, why not, and the fix
- `candidates`: list, search, profile, summary and recruiter menu
- `sample-data`: first load, persistence and reset

## Assumptions

**Rules**
- **A01** A summary with only spaces counts as empty. Summaries are trimmed and limited to 2,000 characters.
- **A02** A summary can be cleared after presenting. Existing presented applications stay; new ones need a summary.
- **A03** A presented application reserves the candidate even if its opening closes later.
- **A04** Drafts with other clients survive a reservation. They can't be presented until the candidate is free, but can be withdrawn.
- **A05** Drafts and presented applications can be withdrawn, even if the opening is closed.
- **A06** Withdrawn is final. Adding again creates a new draft, and the withdrawn one stays as history.
- **A07** Any recruiter can act on any application. The app records who made the last change; sample applications show nobody until they are changed.

**Screen**
- **A08** Clicks are counted from the open profile. A recruiter is already selected, so choosing one costs no click.
- **A09** Closed openings are listed as blocked, not hidden.
- **A10** If several reasons apply, one is shown, in this order: closed, already active, reserved, no summary.
- **A11** Withdrawing a presented application asks for confirmation, because it can free the candidate for other clients. So does reset. Add, present and withdrawing a draft don't.
- **A12** The profile reloads after every action. Between actions it can be out of date, so the server checks again each time; if something changed, the screen shows the reason and refreshes.

**Data**
- **A13** If two recruiters edit the same summary, the first save wins. The second is warned, sees the new summary, keeps their own text and can save again.
- **A14** Anyone with the link can reset the sample data, and it affects everyone.
- **A15** Search ignores upper and lower case. It matches name and role for candidates, title and client for openings.

## Impact

New application: .NET 10 API, Angular 21 frontend, PostgreSQL, Docker Compose.
