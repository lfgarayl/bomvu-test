# Tasks

The human reviews and commits after every group. Test names contain the scenario name.

## 1. Skeleton (backend-dev)

- [x] 1.1 Solution with `src/Api` and `tests/Api.Tests`, `/health`, DbContext, first migration with the partial unique index
- [x] 1.2 Angular 21 app in `src/web`, served by the API
- [x] 1.3 Dockerfile and `compose.yaml`; `docker compose up --build` shows the app at one URL
- [ ] 1.4 Deploy the skeleton to Render and Neon as soon as the accounts exist, with an uptime ping on `/health`

## 2. Rules (test-writer, then backend-dev)

- [x] 2.1 Failing unit tests for `ApplicationRules`: refusals, their reason and fix, and the reason order (A10)
- [x] 2.2 `ApplicationRules` passes them

## 3. API (test-writer, then backend-dev)

- [x] 3.1 Failing API tests for all four specs, except scenarios with simultaneous requests
- [x] 3.2 First load, reset, reads, summary, add, present, withdraw; no lock yet

## 4. Simultaneous actions (test-writer, then backend-dev)

- [x] 4.1 Repeated tests for "Rules hold for simultaneous actions", "Two saves at the same moment" and "Reset during a change"; confirm case 8 fails without the lock and note it in `docs/ai-log.md`
- [x] 4.2 Add the candidate lock (D3) and the reset lock (D7); the tests pass
- [x] 4.3 Compose commands `reset`, `tests` and `case8`

## 5. Frontend (frontend-dev)

- [x] 5.1 Recruiter menu, reset button, candidate list with search
- [x] 5.2 Profile: summary editor with the changed-summary warning, applications with withdraw confirmation, openings with Add or reason and fix
- [x] 5.3 Refresh after every action, keeping an open summary editor; a few component tests

## 6. Review and delivery

- [x] 6.1 README: run, commands, decisions, assumptions, next steps, "How I used AI", "Another way" (150 words at most)
- [x] 6.2 checker: all checks and README commands from a clean clone
- [x] 6.3 spec-reviewer: code and tests against the spec; fix blockers and majors
- [x] 6.4 Final deploy; try the 8 cases on the live link
- [ ] 6.5 Human: screen recording, 3 minutes at most
