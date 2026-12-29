# API contract (frozen)

Backend and frontend are built against this file. If something is missing or wrong, stop and ask; don't change it on one side only.

- JSON in camelCase. Statuses: `draft`, `presented`, `withdrawn`.
- Changes to applications need the header `X-Recruiter-Id`. It is checked first.
- `page` starts at 1 (default 1; lower values count as 1). Pages have 20 items. `total` counts all matches.
- `search` is optional and ignores case. It matches name and role for candidates, title and client for openings.

## Shapes

```ts
interface Recruiter { id: string; name: string }

interface Page<T> { items: T[]; total: number }

interface Block { code: string; reason: string; fix: string }

interface CandidateListItem { id: string; name: string; role: string }

interface CandidateProfile {
  id: string; name: string; role: string;
  summary: string;                 // "" when there is none
  applications: ApplicationItem[]; // presented, draft, withdrawn; then opening title, then id
}

interface ApplicationItem {
  id: string;                      // GUID
  openingTitle: string; clientName: string;
  status: 'draft' | 'presented' | 'withdrawn';
  changedBy: string | null;        // recruiter name; null for unchanged sample data
  presentBlock: Block | null;      // drafts only; null means it can be presented
}

interface OpeningItem {
  id: string; title: string; clientName: string;
  addBlock: Block | null;          // null means the candidate can be added
}
```

## Endpoints

| Method and path | Body | Success |
|---|---|---|
| `GET /api/recruiters` | | 200 `Recruiter[]`, by name |
| `GET /api/candidates?search&page` | | 200 `Page<CandidateListItem>`, by name, then id |
| `GET /api/candidates/{id}` | | 200 `CandidateProfile` |
| `GET /api/candidates/{id}/openings?search&page` | | 200 `Page<OpeningItem>`, open first, then title, then id |
| `PUT /api/candidates/{id}/summary` | `{ summary, previousSummary }` | 204 |
| `POST /api/candidates/{id}/applications` | `{ openingId }` | 201 `{ id }` |
| `POST /api/applications/{id}/present` | | 204 |
| `POST /api/applications/{id}/withdraw` | `{ expectedStatus }`: `draft` or `presented` | 204 |
| `POST /api/sample-data/reset` | | 204 |
| `GET /health` | | 200 |

## Refusals

`application/problem+json` with `status`, `title` and the `Block` fields `code`, `reason` and `fix`. `SUMMARY_CHANGED` also has `currentSummary`.

| Status | Code | Reason | Fix |
|---|---|---|---|
| 409 | `OPENING_CLOSED` | {Opening} is closed. | Choose an open opening. |
| 409 | `ALREADY_ACTIVE` | {Candidate} already has a draft for {Opening}. / {Candidate} is already presented for {Opening}. | Use the existing application in this profile. |
| 409 | `RESERVED_FOR_OTHER_CLIENT` | {Candidate} is reserved for {Client}. | Withdraw the presented application for {Opening} first. / Withdraw the presented applications for {Opening} and {Opening} first. |
| 409 | `SUMMARY_REQUIRED` | {Candidate} has no summary. | Write a summary before presenting. |
| 409 | `NOT_A_DRAFT` | This application is already {status}. | presented: Nothing to do. / withdrawn: Add the candidate to the opening again. |
| 409 | `ALREADY_WITHDRAWN` | This application is already withdrawn. | Add the candidate again if needed. |
| 409 | `STATUS_CHANGED` | This application is now {status}. | Check it and try again. |
| 409 | `SUMMARY_CHANGED` | Another recruiter changed this summary. | Read the new summary, then save again if needed. |
| 400 | `SUMMARY_TOO_LONG` | The summary is longer than 2,000 characters. | Shorten it. |
| 400 | `UNKNOWN_RECRUITER` | No valid recruiter was sent. | Choose a recruiter in the menu. |
| 400 | `INVALID_REQUEST` | The request is missing or has an invalid {field}. | Reload the page and try again. |
| 404 | `CANDIDATE_NOT_FOUND` | This candidate no longer exists. | Go back to the candidate list. |
| 404 | `OPENING_NOT_FOUND` | This opening no longer exists. | Reload the page. |
| 404 | `APPLICATION_NOT_FOUND` | This application no longer exists. | Check the current applications. |

Several openings in a fix are ordered by title and joined with commas and a final "and".

**Order of checks**
- Add: closed, already active, reserved.
- Present: not a draft, closed, reserved, no summary.
- Withdraw: already withdrawn, status changed.
- Summary: too long (after trimming), changed.
