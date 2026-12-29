import { reset, waitForApp } from './app.mjs';

await waitForApp();
await reset();
console.log('Sample data restored.');
