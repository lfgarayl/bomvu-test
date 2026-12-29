# Bomvu: add a candidate to an opening

A recruiter adds a candidate to a job opening in **one click** from their profile. Every opening they can't use says why, and what to do about it.

- **Live app:** https://bomvu-test.onrender.com (free hosting; the first load may take up to a minute)
- **Recording:** _link to add_

## Run it

You only need [Docker](https://www.docker.com/products/docker-desktop/).

| | Command |
|---|---|
| Run the app at http://localhost:8080 | `docker compose up` |
| Reset the sample data | `docker compose run --rm reset` |
| Run all tests | `docker compose run --rm tests` |
| Run case 8, both requests at once | `docker compose run --rm case8` |

The first run downloads and builds everything, so it takes a few minutes. `case8` resets the data first. If port 8080 is taken, set the `APP_PORT` environment variable.

The app also has a **Reset sample data** button.

To run case 8 against the live app: `docker compose run --rm -e APP_URL=https://bomvu-test.onrender.com case8`

## Main decisions

- **One lock per candidate.** Every rule that two recruiters can break at once is about one candidate. Each change locks that candidate's row in PostgreSQL, reads, checks the rules, and saves. The second recruiter waits, then gets the real reason. Without the lock, case 8 broke the rule in 20 of 20 rounds; with it, in none.
- **One place for the rules.** [`ApplicationRules`](src/Api/Domain/ApplicationRules.cs) decides both what the screen shows and what the server accepts, so they can't disagree.
- **.NET 10 and Angular 21**, the stack I know best. One API project with a file per action. Layers or CQRS would add code without solving a problem at this size.
- **PostgreSQL locally and live**, so the locking I test is the locking you use.
- **Spec first, then tests, then code.** The [spec](openspec/changes/add-candidate-to-opening) turns your rules and cases into scenarios, and the scenarios became failing tests before the code. The spec says what to build; the tests prove it.

## Where the test was unclear

- Closed openings are shown as blocked, not hidden. If several reasons apply, one is shown, and "closed" comes first.
- Withdrawing a **presented** application asks for confirmation, because it can free the candidate for other clients.
- If two recruiters edit the same summary, the first save wins. The second is warned, keeps their text and can save again.
- A summary with only spaces counts as empty. Clearing it after presenting is allowed.
- A presented application still reserves the candidate if its opening closes.
- Anyone with the link can reset the data. That is for this test only.

The full list is in the [proposal](openspec/changes/add-candidate-to-opening/proposal.md).

## With more time

1. Login and roles, with a history of every change instead of only the last one.
2. Live updates when another recruiter changes the candidate you are viewing.
3. Search indexes for thousands of candidates, then a read replica. CQRS only if search needs its own data model.
4. A warning before leaving the page with an unsaved summary.
5. More Browser tests for the 8 cases.
6. AI component to extract and select skills from a specific input of a recruiter.

## How I used AI

I used Claude Code with OpenSpec. I approved the plan, the assumptions and the API contract before any code, then used separate agents for tests, backend, frontend and review. The API contract was fixed first so backend and frontend could be built in parallel. I made every commit.

I changed some of its proposals. It suggested that the last summary save should win; I chose the first, with a warning, so nobody's work is lost silently. I also chose to ask for confirmation before withdrawing a presented application.

It also got things wrong. Its first concurrency tests only checked that a change *waits* for the lock, so code that read the data before locking would have passed. The test now changes the data during the wait and checks that the decision uses it. More examples are in the [AI log](docs/ai-log.md).

## Another way

Stop the process of asking the recruiter to pick an opening. While a recruiter read a profile, they press one key that represents: "I like this person".

The system already knows which openings are open, which clients the candidate is free for, and what each job needs. I would create a feature for suggestions on the two or three best openings, creates the drafts, and puts them in a queue. Later the recruiter goes through the queue once, for all candidates, and presents or discards each draft.

 So if a candidate becomes free, or a closed opening reopens, the suggestion shows up by itself.

The work changes from searching and adding to deciding. The risk is trusting bad suggestions, so I would start by only suggesting, and measure how often recruiters agree before creating drafts automatically.

I would add AI in the middle of the process as well, a component that extract the input of the desired skills for a candidate and retrieve the data from a database based on the structured output selected by the component, it allows interactive, speed and specific search on so many parameters that a candidate can have based on the multiple requirements of an open position.
