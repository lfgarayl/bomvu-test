// Shared by the commands: where the app is, and waiting until it answers
export const url = process.env.APP_URL ?? 'http://app:8080';

export async function waitForApp() {
  for (let second = 0; second < 90; second++) {
    const up = await fetch(`${url}/health`).then((r) => r.ok, () => false);
    if (up) return;
    await new Promise((resolve) => setTimeout(resolve, 1000));
  }
  throw new Error(`The app at ${url} does not answer.`);
}

export async function reset() {
  const response = await fetch(`${url}/api/sample-data/reset`, { method: 'POST' });
  if (!response.ok) throw new Error(`Reset failed with ${response.status}.`);
}
