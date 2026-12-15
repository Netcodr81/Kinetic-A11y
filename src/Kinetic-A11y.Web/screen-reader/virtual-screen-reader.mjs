import { readFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";

export const virtualScreenReaderModuleUrl =
  "https://kinetic-a11y-vsr.invalid/__guidepup/virtual-screen-reader.js";

const browserBundlePath = fileURLToPath(
  import.meta.resolve("@guidepup/virtual-screen-reader/browser.js"),
);
const browserBundle = await readFile(browserBundlePath, "utf8");

export async function registerVirtualScreenReaderRoute(context) {
  await context.route(virtualScreenReaderModuleUrl, (route) =>
    route.fulfill({
      status: 200,
      contentType: "text/javascript; charset=utf-8",
      headers: { "access-control-allow-origin": "*" },
      body: browserBundle,
    }),
  );
}

export async function readPageWithVirtualScreenReader(page, maxSteps = 5000) {
  return page.evaluate(
    async ({ moduleUrl, stepLimit }) => {
      const { virtual } = await import(moduleUrl);
      await virtual.start({ container: document.body });
      try {
        let phrase = await virtual.lastSpokenPhrase();
        let steps = 0;
        while (phrase.toLowerCase() !== "end of document" && steps < stepLimit) {
          await virtual.next();
          phrase = await virtual.lastSpokenPhrase();
          steps++;
        }

        if (phrase.toLowerCase() !== "end of document") {
          throw new Error("Virtual screen reader did not reach end of document.");
        }

        const phrases = await virtual.spokenPhraseLog();
        return {
          phrases: phrases.slice(0, 5000).map((value) => String(value).slice(0, 2000)),
          title: document.title.trim(),
          unnamedLinks: findUnnamed('a[href], area[href]'),
          unnamedControls: findUnnamed(
            'button, input:not([type="hidden"]), select, textarea, [role="button"], [role="link"]',
          ),
        };
      } finally {
        await virtual.stop();
      }

      function findUnnamed(selector) {
        return [...document.querySelectorAll(selector)]
          .filter((element) => {
            if (
              element.closest('[aria-hidden="true"], [hidden], [inert]') ||
              element.getClientRects().length === 0
            ) {
              return false;
            }

            const labelledBy = (element.getAttribute("aria-labelledby") ?? "")
              .split(/\s+/)
              .map((id) => document.getElementById(id)?.textContent ?? "")
              .join(" ");
            const labels = element.labels
              ? [...element.labels].map((label) => label.textContent ?? "").join(" ")
              : "";
            const name =
              element.getAttribute("aria-label") ||
              labelledBy ||
              labels ||
              element.getAttribute("alt") ||
              element.getAttribute("title") ||
              element.value ||
              element.innerText ||
              element.textContent ||
              "";
            return !name.trim();
          })
          .slice(0, 100)
          .map(getCssSelector);
      }

      function getCssSelector(element) {
        const segments = [];
        let current = element;
        while (current && segments.length < 8) {
          if (current === document.body) {
            segments.unshift("body");
            break;
          }

          const parent = current.parentElement;
          const siblings = parent
            ? [...parent.children].filter((sibling) => sibling.localName === current.localName)
            : [current];
          const position = siblings.indexOf(current) + 1;
          segments.unshift(`${current.localName}:nth-of-type(${position})`);
          current = parent;
        }

        return segments.join(" > ");
      }
    },
    { moduleUrl: virtualScreenReaderModuleUrl, stepLimit: maxSteps },
  );
}
