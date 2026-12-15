import assert from "node:assert/strict";
import { chromium } from "@playwright/test";
import {
  readPageWithVirtualScreenReader,
  registerVirtualScreenReaderRoute,
} from "./virtual-screen-reader.mjs";
import { createChecks } from "./runner.mjs";

const browser = await chromium.launch({ headless: true });
try {
  const context = await browser.newContext();
  await registerVirtualScreenReaderRoute(context);
  const page = await context.newPage();
  await page.setContent(`
    <!doctype html>
    <html lang="en">
      <head><title>Virtual screen reader smoke test</title></head>
      <body><main><h1>Smoke test</h1><a href="#done">Named link</a><a href="#done"></a><button aria-label="Continue"></button><button></button></main></body>
    </html>
  `);
  const evidence = await readPageWithVirtualScreenReader(page);
  assert.equal(evidence.title, "Virtual screen reader smoke test");
  assert.deepEqual(evidence.unnamedLinks, ["body > main:nth-of-type(1) > a:nth-of-type(2)"]);
  assert.deepEqual(evidence.unnamedControls, ["body > main:nth-of-type(1) > button:nth-of-type(2)"]);
  assert.ok(evidence.phrases.some((phrase) => phrase.toLowerCase() === "end of document"));

  const checks = createChecks(evidence);
  const linkCheck = checks.find((check) => check.testId === "generic.link-name");
  const controlCheck = checks.find((check) => check.testId === "generic.control-name");
  const titleCheck = checks.find((check) => check.testId === "generic.document-title");
  assert.equal(linkCheck.actual, "1 visible link is missing an accessible name.");
  assert.equal(linkCheck.message, "Give each affected link an accessible name. Use the selector hints below to locate the links.");
  assert.equal(linkCheck.target, evidence.unnamedLinks[0]);
  assert.equal(controlCheck.actual, "1 visible interactive control is missing an accessible name.");
  assert.equal(controlCheck.target, evidence.unnamedControls[0]);
  assert.equal(titleCheck.status, "passed");

  const missingTitleCheck = createChecks({ ...evidence, title: "" })
    .find((check) => check.testId === "generic.document-title");
  assert.equal(missingTitleCheck.message, "Add a descriptive, non-empty <title> element inside the page head.");
  assert.equal(missingTitleCheck.target, "head > title");

  const crowdedLinkCheck = createChecks({
    ...evidence,
    unnamedLinks: Array.from({ length: 100 }, (_, index) => `body > a:nth-of-type(${index + 1})`),
  }).find((check) => check.testId === "generic.link-name");
  assert.equal(crowdedLinkCheck.actual, "At least 100 visible links are missing accessible names.");
  assert.equal(crowdedLinkCheck.target.split("\n").length, 10);
  assert.ok(crowdedLinkCheck.target.length <= 2048);
  await context.close();
  console.log("Virtual screen reader browser integration passed.");
} finally {
  await browser.close();
}
