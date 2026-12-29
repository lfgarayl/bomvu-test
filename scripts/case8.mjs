// Case 8: two recruiters present Peter Vale at the same moment, to different clients
import { reset, url, waitForApp } from './app.mjs';

const profile = async () => (await fetch(`${url}/api/candidates/k6`)).json();

async function present(recruiter, recruiterId, application) {
  const response = await fetch(`${url}/api/applications/${application.id}/present`, {
    method: 'POST',
    headers: { 'X-Recruiter-Id': recruiterId },
  });
  const refusal = response.ok ? null : await response.json().catch(() => ({}));
  return { recruiter, opening: application.openingTitle, status: response.status, refusal };
}

await waitForApp();
await reset();
const drafts = (await profile()).applications;
const draftFor = (title) => drafts.find((a) => a.openingTitle === title);

// Promise.all sends both requests without waiting for either answer
const results = await Promise.all([
  present('Dana', 'r1', draftFor('Customer Support Agent')),
  present('Omar', 'r2', draftFor('Sales Representative')),
]);

for (const { recruiter, opening, status, refusal } of results) {
  console.log(`${recruiter} presents to ${opening}: ${status}`);
  if (refusal) console.log(`  ${refusal.code}: ${refusal.reason} ${refusal.fix}`);
}

const saved = (await profile()).applications;
console.log('Saved:');
for (const a of saved) console.log(`  ${a.openingTitle} (${a.clientName}): ${a.status}`);

const passed =
  results.filter((r) => r.status === 204).length === 1 &&
  results.filter((r) => r.status === 409 && r.refusal.code === 'RESERVED_FOR_OTHER_CLIENT').length === 1 &&
  saved.filter((a) => a.status === 'presented').length === 1;
console.log(passed ? 'PASS: exactly one succeeded.' : 'FAIL: the rule was broken.');
process.exitCode = passed ? 0 : 1;
