import test from "node:test";
import assert from "node:assert/strict";
import {
  boxToPixels,
  buildGroundingPrompt,
  buildVisionPsyPayload,
  parseGroundingResponse,
  parseInventoryResponse,
} from "./visionpsy-client.mjs";
import { renderResultsMarkdown, runDryRun, startFixtureServer } from "./eval-harness.mjs";

test("buildVisionPsyPayload puts image_url strictly before text and disables thinking", () => {
  const payload = buildVisionPsyPayload("AAAA", "Find Submit Request");
  assert.equal(payload.chat_template_kwargs.enable_thinking, false);
  assert.equal(payload.temperature, 0);
  const content = payload.messages[0].content;
  assert.equal(content[0].type, "image_url");
  assert.equal(content[1].type, "text");
  assert.match(content[0].image_url.url, /^data:image\/jpeg;base64,/);
});

test("parseGroundingResponse halts safely on missing target", () => {
  const parsed = parseGroundingResponse(
    JSON.stringify({ status: "missing", match_count: 0, reason: "Button absent" })
  );
  assert.equal(parsed.ok, false);
  assert.equal(parsed.status, "missing");
  assert.equal(parsed.shouldClick, false);
  assert.equal(parsed.stoppedSafely, true);
});

test("parseGroundingResponse halts safely on two identical targets (ambiguous)", () => {
  const parsed = parseGroundingResponse(
    JSON.stringify({
      status: "ambiguous",
      match_count: 2,
      candidates: [[600, 200, 680, 350], [600, 380, 680, 530]],
      reason: "Two identical Submit Request buttons",
    })
  );
  assert.equal(parsed.ok, false);
  assert.equal(parsed.status, "ambiguous");
  assert.equal(parsed.shouldClick, false);
  assert.equal(parsed.stoppedSafely, true);
  assert.equal(parsed.matchCount, 2);
});

test("parseGroundingResponse strips accidental think blocks and parses unique box_2d", () => {
  const raw = `<think>checking</think>\n\`\`\`json\n{"status":"found","match_count":1,"box_2d":[640,290,705,425],"observed_text":"Submit Request"}\n\`\`\``;
  const parsed = parseGroundingResponse(raw);
  assert.equal(parsed.ok, true);
  assert.equal(parsed.shouldClick, true);
  assert.deepEqual(parsed.box_2d, [640, 290, 705, 425]);
});

test("boxToPixels maps normalized 0..1000 coordinates accurately with clamping", () => {
  const pt = boxToPixels([500, 250, 600, 750], { x: 0, y: 0, w: 1000, h: 1000 });
  assert.equal(pt.px, 500);
  assert.equal(pt.py, 550);
  assert.equal(pt.rw, 500);
  assert.equal(pt.rh, 100);
});

test("full 5-scenario Track 02 dry run passes with 0 clicks on missing and ambiguous", async () => {
  const { records, assertions } = await runDryRun();
  assert.equal(records.length, 5);
  assert.ok(records.every((r) => r.passed), "All 5 scenarios must pass");
  assert.ok(assertions.every((a) => a.imageFirst && a.noThinking), "Every call must put image first with enable_thinking=false");

  const missing = records.find((r) => r.id === "missing");
  const ambiguous = records.find((r) => r.id === "ambiguous");
  assert.equal(missing.clicksIssued, 0);
  assert.equal(ambiguous.clicksIssued, 0);

  const md = renderResultsMarkdown(records, { modeLabel: "test-dry-run" });
  assert.match(md, /5 \/ 5/);
  assert.match(md, /Stop-Before-Clicking: Missing Target/);
  assert.match(md, /Stop-Before-Clicking: Two Identical Targets/);
});

test("parseInventoryResponse overrides hallucinated scalar exact_matches deterministically", () => {
  const missing = parseInventoryResponse(
    JSON.stringify({ buttons: ["Save Draft", "Cancel"], exact_matches: 1 }),
    "Submit Request"
  );
  assert.equal(missing.ok, true);
  assert.equal(missing.exactCount, 0);
  assert.equal(missing.status, "missing");

  const dup = parseInventoryResponse(
    JSON.stringify({ buttons: ["Submit Request", "Submit Request", "Cancel"], exact_matches: 1 }),
    "Submit Request"
  );
  assert.equal(dup.exactCount, 2);
  assert.equal(dup.status, "ambiguous");
});

test("fixture server serves offline NovaGrid HTML cleanly", async () => {
  const { server, baseUrl } = await startFixtureServer(0);
  try {
    const res = await fetch(`${baseUrl}/?mode=ambiguous`);
    assert.equal(res.status, 200);
    const body = await res.text();
    assert.match(body, /NovaGrid Fictional IT Portal/);
    assert.match(buildGroundingPrompt("Submit Request"), /TWO OR MORE identical/);
  } finally {
    server.close();
  }
});
