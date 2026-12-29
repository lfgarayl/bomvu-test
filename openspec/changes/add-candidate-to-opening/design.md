# Design

## Context

Eight hours in total. The rules under simultaneous use carry the most weight, and reviewers use a public link.

## Goals / Non-Goals

**Goals:** correct rules under concurrency, one source for every answer, one command to run, code that is easy to explain.

**Non-Goals:** layers, CQRS, repositories, login.

## Decisions

### D1. One API project with feature folders
`Domain/` (rules, no EF Core or HTTP), `Features/` (one file per action), `Data/` (DbContext, migrations, lock). *Rejected:* Clean Architecture and CQRS with MediatR, which add projects and indirection for ten endpoints.

### D2. One class decides
`ApplicationRules.CanAdd` and `CanPresent` are pure functions that return "allowed", or a code, reason and fix. The openings list, the profile and the writes all call them, so screen and server can't disagree.

### D3. Lock the candidate row
Every rule that can conflict is about one candidate, so that row is the lock.

1. Begin a transaction (Read Committed).
2. `SELECT ... FROM candidates WHERE id = @id FOR UPDATE`.
3. Read applications and opening **after** the lock, never before.
4. Decide with `ApplicationRules`; save, or return 409.

Present and withdraw first look up the application's candidate id without tracking, lock the candidate, then read the application. Withdraw also compares the status the recruiter saw, so a stale screen can't skip the confirmation (A11). Editing the summary takes the same lock, then compares the stored summary with the one the recruiter started from (A13). Comparing the text avoids a version column.

A partial unique index on `(candidate_id, opening_id) WHERE status <> 'withdrawn'` backs rule 2 in the database.

*Rejected:* Serializable isolation (needs retries), a version column (the loser gets "try again" instead of the real reason), an in-process lock (fails with two servers).

### D4. PostgreSQL everywhere
Docker locally, Neon live: the same locking in both. *Rejected:* SQLite, because the free host loses local files on restart.

### D5. One container
ASP.NET Core serves the API and the built Angular app: one URL, no CORS. `/health` does not touch the database, so uptime pings don't use up the free database hours.

### D6. Eligibility without a query per opening
Load the candidate's active applications once and a page of openings once, then decide in memory.

### D7. Reset
One transaction: `LOCK TABLE candidates IN EXCLUSIVE MODE`, delete, insert from `sample-data.json`. That lock conflicts with `FOR UPDATE`, so a reset and a write never overlap, while reads continue.

### D8. Commands need only Docker
Compose services `app` and `db`, plus `reset`, `tests` and `case8`, run with `docker compose run --rm`. `reset` and `case8` call the API and start the app if it isn't running. Tests use a separate database on the same server and do not run in parallel, because they share it. `case8` resets the data, sends both requests in parallel, and prints both answers and the saved rows. It fails unless one succeeded, the other got 409 `RESERVED_FOR_OTHER_CLIENT`, and one presented row exists.

## API

Changes to applications need `X-Recruiter-Id`. Refusals are ProblemDetails with `code`, `reason` and `fix`. Unknown ids return 404. Application ids are GUIDs, so an id from before a reset never matches a new application.

| Method and path | Result |
|---|---|
| `GET /api/recruiters` | `[{id, name}]` |
| `GET /api/candidates?search&page` | `{items: [{id, name, role}], total}` |
| `GET /api/candidates/{id}` | `{id, name, role, summary, applications: [{id, openingTitle, clientName, status, changedBy, presentBlock}]}` |
| `GET /api/candidates/{id}/openings?search&page` | `{items: [{id, title, clientName, addBlock}], total}` |
| `PUT /api/candidates/{id}/summary` `{summary, previousSummary}` | 204, or 409 `SUMMARY_CHANGED` with `currentSummary` |
| `POST /api/candidates/{id}/applications` `{openingId}` | 201 |
| `POST /api/applications/{id}/present` | 204 |
| `POST /api/applications/{id}/withdraw` `{expectedStatus}` | 204 |
| `POST /api/sample-data/reset` | 204 |
| `GET /health` | 200 |

`addBlock` and `presentBlock` are `null`, or `{code, reason, fix}`. `presentBlock` is only filled for drafts. `changedBy` is `null` for unchanged sample data. Pages have 20 items, ordered by name or title and then id; openings list open ones first. The screen shows "Load more" only when there are more, and it is the first thing to cut.

### Refusals

All are 409 unless noted.

| Code | Reason | Fix |
|---|---|---|
| `OPENING_CLOSED` | The opening is closed | Choose an open opening |
| `ALREADY_ACTIVE` | The candidate already has a draft, or is already presented, there | Use that application in the candidate's applications |
| `RESERVED_FOR_OTHER_CLIENT` | Reserved for the named client | Withdraw the named presented applications |
| `SUMMARY_REQUIRED` | The candidate has no summary | Write a summary |
| `NOT_A_DRAFT` | The application is already presented or withdrawn | If presented, nothing to do; if withdrawn, add the candidate again |
| `ALREADY_WITHDRAWN` | The application is already withdrawn | Nothing to do; add the candidate again if needed |
| `STATUS_CHANGED` | The application changed since the screen loaded | Check its current status and try again |
| `APPLICATION_NOT_FOUND` (404) | The application no longer exists | Use the refreshed list |
| `SUMMARY_CHANGED` | Another recruiter changed the summary | Read the new summary, then save again if needed |
| `UNKNOWN_RECRUITER` (400) | No valid recruiter was sent | Choose a recruiter in the menu |

## Risks / Trade-offs

- **The concurrency test passes by luck** → repeat it, and check once that it fails with the lock removed.
- **The free host sleeps** → uptime ping on `/health`.
- **Public reset** → accepted for invented data (A14).
