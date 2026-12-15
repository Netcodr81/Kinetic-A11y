import assert from "node:assert/strict";
import { chromium } from "@playwright/test";
import {
  readPageWithVirtualScreenReader,
  registerVirtualScreenReaderRoute,
} from "./virtual-screen-reader.mjs";

const browser = await chromium.launch({ headless: true });
try {
  const context = await browser.newContext();
  await registerVirtualScreenReaderRoute(context);
  const page = await context.newPage();
  await page.setContent(`
    <!doctype html>
    <html lang="en">
      <head><title>Virtual screen reader smoke test</title></head>
      <body><main><h1>Smoke test</h1><a href="#done">Named link</a><button aria-label="Continue"></button></main></body>
    </html>
  `);
  const evidence = await readPageWithVirtualScreenReader(page);
  assert.equal(evidence.title, "Virtual screen reader smoke test");
  assert.deepEqual(evidence.unnamedLinks, []);
  assert.deepEqual(evidence.unnamedControls, []);
  assert.ok(evidence.phrases.some((phrase) => phrase.toLowerCase() === "end of document"));
  await context.close();
  console.log("Virtual screen reader browser integration passed.");
} finally {
  await browser.close();
}
