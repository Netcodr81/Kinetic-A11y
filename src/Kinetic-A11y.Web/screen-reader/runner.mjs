import { chromium } from "@playwright/test";
import { mkdir, readFile, rename, writeFile } from "node:fs/promises";
import { createRequire } from "node:module";
import { lookup } from "node:dns/promises";
import { isIP } from "node:net";
import path from "node:path";
import { fileURLToPath } from "node:url";
import {
  readPageWithVirtualScreenReader,
  registerVirtualScreenReaderRoute,
} from "./virtual-screen-reader.mjs";

const require = createRequire(import.meta.url);
const packageVersion = await readPackageVersion("@guidepup/virtual-screen-reader");
const playwrightVersion = await readPackageVersion("@playwright/test");
const schemaVersion = 1;
export async function runManifest(manifestPath) {
  const manifest = JSON.parse(await readFile(manifestPath, "utf8"));
  validateManifest(manifest);
  const artifactDirectory = path.resolve(manifest.artifactDirectory);
  const resultPath = path.resolve(manifest.resultPath);
  if (!isWithin(artifactDirectory, resultPath)) {
    throw new Error("Result path is outside the job artifact directory.");
  }

  await mkdir(artifactDirectory, { recursive: true });
  let browser;
  let context;
  let result;
  const startedAt = Date.now();
  try {
    if (
      packageVersion !== manifest.expectedVirtualScreenReaderVersion ||
      playwrightVersion !== manifest.expectedPlaywrightVersion
    ) {
      throw Object.assign(new Error("Installed screen-reader package versions do not match configuration."), {
        code: "runtime-version-mismatch",
      });
    }

    const url = new URL(manifest.pageUrl);
    if (!isPublicHttpUrl(url) || !manifest.allowedHosts.includes(url.hostname.toLowerCase())) {
      throw Object.assign(new Error("Page URL is not an allowed public HTTP(S) destination."), {
        code: "blocked-destination",
      });
    }

    browser = await chromium.launch({ headless: true });
    context = await browser.newContext({
      viewport: { width: 1280, height: 720 },
      recordVideo: { dir: artifactDirectory },
    });
    await context.route("**/*", async (route) => {
      const requestUrl = route.request().url();
      if (requestUrl === "https://kinetic-a11y-vsr.invalid/__guidepup/virtual-screen-reader.js") {
        throw new Error("Virtual screen reader module route was not registered.");
      }

      try {
        const target = new URL(requestUrl);
        if (!isPublicHttpUrl(target) || !(await resolvesToPublicAddress(target.hostname))) {
          await route.abort("blockedbyclient");
          return;
        }
        if (
          route.request().isNavigationRequest() &&
          !manifest.allowedHosts.includes(target.hostname.toLowerCase())
        ) {
          await route.abort("blockedbyclient");
          return;
        }
        await route.continue();
      } catch {
        await route.abort("blockedbyclient");
      }
    });
    await registerVirtualScreenReaderRoute(context);

    const page = await context.newPage();
    await context.tracing.start({ screenshots: true, snapshots: true });
    const response = await page.goto(manifest.pageUrl, {
      waitUntil: "domcontentloaded",
      timeout: manifest.timeoutMs,
    });
    if (!response) {
      throw Object.assign(new Error("Page navigation returned no HTTP response."), {
        code: "navigation-no-response",
      });
    }
    if (response.status() === 401) {
      throw Object.assign(new Error("Authentication-required pages are excluded."), {
        code: "authentication-required",
      });
    }
    if (response.status() >= 500) {
      throw Object.assign(new Error(`Page returned HTTP ${response.status()}.`), {
        code: "navigation-server-error",
      });
    }
    if (!response.ok()) {
      throw Object.assign(new Error(`Page returned HTTP ${response.status()}.`), {
        code: "navigation-http-error",
      });
    }

    await page.waitForTimeout(500);
    const pageEvidence = await readPageWithVirtualScreenReader(page);
    const transcript = pageEvidence.phrases.join("\n").slice(0, 200000);
    const checks = createChecks(pageEvidence);
    const screenshotPath = path.join(artifactDirectory, "screenshot.png");
    await page.screenshot({ path: screenshotPath, fullPage: false, animations: "disabled" });
    await writeFile(path.join(artifactDirectory, "transcript.txt"), transcript, "utf8");
    await context.tracing.stop({ path: path.join(artifactDirectory, "trace.zip") });

    result = {
      schemaVersion,
      status: checks.some((check) => check.status === "failed") ? "failed" : "passed",
      pageUrl: manifest.pageUrl,
      engine: "Guidepup Virtual Screen Reader",
      engineVersion: packageVersion,
      browserVersion: browser.version(),
      durationMilliseconds: Date.now() - startedAt,
      transcript,
      checks,
      artifacts: [
        { kind: "screenshot", path: "screenshot.png" },
        { kind: "transcript", path: "transcript.txt" },
      ],
    };

    result.artifacts.push({ kind: "trace", path: "trace.zip" });
  } catch (error) {
    result = {
      schemaVersion,
      status: "unavailable",
      pageUrl: manifest.pageUrl,
      engine: "Guidepup Virtual Screen Reader",
      engineVersion: packageVersion,
      browserVersion: browser?.version() ?? null,
      durationMilliseconds: Date.now() - startedAt,
      transcript: "",
      checks: [],
      artifacts: [],
      errorCode: error?.code ?? "worker-execution-failed",
      errorMessage: String(error?.message ?? error).slice(0, 1000),
    };
  } finally {
    if (context) {
      try {
        await context.close();
        const videoFile = await findVideo(artifactDirectory);
        if (videoFile) {
          const videoPath = path.join(artifactDirectory, "video.webm");
          if (videoFile !== videoPath) {
            await rename(videoFile, videoPath);
          }
          result?.artifacts.push({ kind: "video", path: "video.webm" });
        }
      } catch {
        result ??= unavailableResult(manifest.pageUrl, "artifact-finalization-failed");
      }
    }
    await browser?.close();
  }

  const temporaryPath = `${resultPath}.tmp`;
  await writeFile(temporaryPath, JSON.stringify(result), "utf8");
  await rename(temporaryPath, resultPath);
  return result;
}

function createChecks(evidence) {
  const unnamedLinks = evidence.unnamedLinks.join(", ");
  const unnamedControls = evidence.unnamedControls.join(", ");
  return [
    check("2.4.2", "A", "generic.document-title", "A non-empty document title", evidence.title || "(empty)",
      evidence.title.length > 0),
    check("2.4.4", "A", "generic.link-name", "Every visible link has an accessible name",
      unnamedLinks || "All visible links have names", evidence.unnamedLinks.length === 0),
    check("4.1.2", "A", "generic.control-name", "Every visible interactive control has an accessible name",
      unnamedControls || "All visible controls have names", evidence.unnamedControls.length === 0),
    ...[
      ["1.3.1", "A", "generic.structure", "Heading and landmark structure needs manual review."],
      ["1.3.2", "A", "generic.reading-order", "Meaningful reading order needs manual review."],
      ["2.4.3", "A", "generic.focus-order", "Keyboard focus order needs manual review."],
      ["2.4.6", "AA", "generic.heading-purpose", "Heading purpose needs manual review."],
      ["2.4.7", "AA", "generic.focus-visible", "Focus visibility needs manual review."],
      ["2.4.11", "AA", "generic.focus-not-obscured", "Focus visibility and obscuration need manual review."],
      ["3.2.1", "A", "generic.focus-change", "Unexpected context changes on focus need manual review."],
      ["3.3.2", "A", "generic.input-labels", "Instructions and labels need manual review."],
    ].map(([criterionId, level, testId, message]) => ({
      criterionId,
      level,
      status: "manual-review",
      testId,
      expected: "A human reviewer evaluates this criterion.",
      actual: "Not automated by the generic VSR checks.",
      message,
      target: null,
    })),
  ];
}

function check(criterionId, level, testId, expected, actual, passed) {
  return {
    criterionId,
    level,
    status: passed ? "passed" : "failed",
    testId,
    expected,
    actual,
    message: passed ? null : `${expected}; received: ${actual}`,
    target: null,
  };
}

function validateManifest(manifest) {
  if (
    manifest?.schemaVersion !== schemaVersion ||
    typeof manifest.pageUrl !== "string" ||
    typeof manifest.artifactDirectory !== "string" ||
    typeof manifest.resultPath !== "string" ||
    typeof manifest.expectedVirtualScreenReaderVersion !== "string" ||
    typeof manifest.expectedPlaywrightVersion !== "string" ||
    !Array.isArray(manifest.allowedHosts) ||
    !Number.isInteger(manifest.timeoutMs) ||
    manifest.timeoutMs < 1000 ||
    manifest.timeoutMs > 300000
  ) {
    throw new Error("Invalid screen-reader worker manifest.");
  }
}

async function readPackageVersion(packageName) {
  let directory = path.dirname(require.resolve(packageName));
  while (directory !== path.dirname(directory)) {
    const packagePath = path.join(directory, "package.json");
    try {
      const metadata = JSON.parse(await readFile(packagePath, "utf8"));
      if (metadata.name === packageName && typeof metadata.version === "string") {
        return metadata.version;
      }
    } catch (error) {
      if (error?.code !== "ENOENT") throw error;
    }
    directory = path.dirname(directory);
  }
  throw new Error(`Could not resolve package version for ${packageName}.`);
}

function isPublicHttpUrl(url) {
  return (
    (url.protocol === "http:" || url.protocol === "https:") &&
    !url.username &&
    !url.password &&
    Boolean(url.hostname)
  );
}

async function resolvesToPublicAddress(hostname) {
  if (isIP(hostname)) return isPublicAddress(hostname);
  const addresses = await lookup(hostname, { all: true, verbatim: true });
  return addresses.length > 0 && addresses.every(({ address }) => isPublicAddress(address));
}

function isPublicAddress(address) {
  if (address.includes(":")) {
    const normalized = address.toLowerCase();
    return normalized.startsWith("2") || normalized.startsWith("3");
  }
  const octets = address.split(".").map(Number);
  if (octets.length !== 4 || octets.some((value) => !Number.isInteger(value) || value < 0 || value > 255)) {
    return false;
  }
  const [a, b, c] = octets;
  return !(
    a === 0 ||
    a === 10 ||
    a === 127 ||
    a >= 224 ||
    (a === 100 && b >= 64 && b <= 127) ||
    (a === 169 && b === 254) ||
    (a === 172 && b >= 16 && b <= 31) ||
    (a === 192 && (b === 0 || b === 168)) ||
    (a === 198 && (b === 18 || b === 19 || b === 51 && c === 100)) ||
    (a === 203 && b === 0 && c === 113)
  );
}

function isWithin(directory, file) {
  const relative = path.relative(directory, file);
  return relative !== "" && !relative.startsWith("..") && !path.isAbsolute(relative);
}

async function findVideo(directory) {
  const { readdir } = await import("node:fs/promises");
  const files = await readdir(directory);
  const videoFile = files.find((file) => file.endsWith(".webm"));
  return videoFile
    ? path.join(directory, videoFile)
    : null;
}

function unavailableResult(pageUrl, errorCode) {
  return {
    schemaVersion,
    status: "unavailable",
    pageUrl,
    engine: "Guidepup Virtual Screen Reader",
    engineVersion: packageVersion,
    browserVersion: null,
    durationMilliseconds: 0,
    transcript: "",
    checks: [],
    artifacts: [],
    errorCode,
    errorMessage: errorCode,
  };
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    await runManifest(process.argv[2]);
  } catch (error) {
    console.error(String(error?.message ?? error).slice(0, 1000));
    process.exitCode = 1;
  }
}
