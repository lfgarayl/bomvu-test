# Tasks

The human reviews and commits after every group. Test names contain the scenario name.

## 1. Skeleton (backend-dev)

- [ ] 1.1 Solution with `src/Api` and `tests/Api.Tests`, `/health`, DbContext, first migration with the partial unique index
- [ ] 1.2 Angular 21 app in `src/web`, served by the API
- [ ] 1.3 Dockerfile and `compose.yaml`; `docker compose up --build` shows the app at one URL
- [ ] 1.4 Deploy the skeleton to Render and Neon as soon as the accounts exist, with an uptime ping on `/health`

## 2. Rules (test-writer, then backend-dev)

- [ ] 2.1 Failing unit tests for `ApplicationRules`: refusals, their reason and fix, and the reason order (A10)
- [ ] 2.2 `ApplicationRules` passes them

## 3. API (test-writer, then backend-dev)

- [ ] 3.1 Failing API tests for all four specs, except scenarios with simultaneous requests
- [ ] 3.2 First load, reset, reads, summary, add, present, withdraw; no lock yet

## 4. Simultaneous actions (test-writer, then backend-dev)

- [ ] 4.1 Repeated tests for "Rules hold for simultaneous actions", "Two saves at the same moment" and "Reset during a change"; confirm case 8 fails without the lock and note it in `docs/ai-log.md`
- [ ] 4.2 Add the candidate lock (D3) and the reset lock (D7); the tests pass
- [ ] 4.3 Compose commands `reset`, `tests` and `case8`

## 5. Frontend (frontend-dev)

- [ ] 5.1 Recruiter menu, reset button, candidate list with search
- [ ] 5.2 Profile: summary editor with the changed-summary warning, applications with withdraw confirmation, openings with Add or reason and fix
- [ ] 5.3 Refresh after every action, keeping an open summary editor; a few component tests

## 6. Review and delivery

- [ ] 6.1 README: run, commands, decisions, assumptions, next steps, "How I used AI", "Another way" (150 words at most)
- [ ] 6.2 checker: all checks and README commands from a clean clone
- [ ] 6.3 spec-reviewer: code and tests against the spec; fix blockers and majors
- [ ] 6.4 Final deploy; try the 8 cases on the live link
- [ ] 6.5 Human: screen recording, 3 minutes at most
