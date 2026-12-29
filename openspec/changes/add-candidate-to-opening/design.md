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

Frozen in `docs/api-contract.md`: shapes, endpoints, refusals and order of checks. Application ids are GUIDs, so an id from before a reset never matches a new application. "Load more" is shown only when there are more items, and it is the first thing to cut.

## Risks / Trade-offs

- **The concurrency test passes by luck** → repeat it, and check once that it fails with the lock removed.
- **The free host sleeps** → uptime ping on `/health`.
- **Public reset** → accepted for invented data (A14).
