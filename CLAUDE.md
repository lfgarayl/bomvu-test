# CLAUDE.md

A small web app: a recruiter adds a candidate to a job opening in three clicks or fewer and always knows why a candidate can't be added.

## Working rules

1. **The spec is the source of truth:** `openspec/`. If the spec is ambiguous or disagrees with the code, stop and ask.
2. **The human commits.** Never run `git commit` or `git push`. Finish each task group with the files changed, why, and a suggested commit message.
3. **Tests first** for rules and API: write the failing test from a scenario, then the code.
4. **Log AI corrections** in `docs/ai-log.md`: what was wrong, how it was found, what was done.
5. **Keep it small.** No features, layers or packages the spec does not need.
6. **Public repository:** no secrets or personal data.

## Conventions

- **Backend:** .NET 10, one Minimal API project, one file per action in `Features/`. `Domain/` has no EF Core or HTTP references. No MediatR and no repositories.
- **Packages:** pin Microsoft, EF Core and Npgsql packages to `10.*`; version 11 does not support .NET 10.
- **Writes:** open a transaction, lock the candidate row, read, decide with `ApplicationRules`, save. Reads never lock.
- **API:** `docs/api-contract.md` is frozen. Errors are ProblemDetails with a stable `code`.
- **Frontend:** Angular 21, standalone components, signals. It shows the server's answers and never re-implements a rule.
- **Tests:** xUnit on real PostgreSQL. Test names contain the scenario name.

## Subagents (`.claude/agents/`)

| Agent | Use for |
|---|---|
| `spec-reviewer` | Independent review of the spec, or of code against it. Read-only |
| `test-writer` | Failing tests from scenarios |
| `backend-dev` | Backend code that makes the tests pass |
| `frontend-dev` | Angular pages |
| `checker` | Build, tests and spec validation |
