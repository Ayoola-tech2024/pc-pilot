// Zero-dependency QVAC VisionPsy2-850M OpenAI-compatible vision client
// Enforces official QVAC inference rules:
//   1. Image content part ALWAYS placed BEFORE the text question.
//   2. chat_template_kwargs: { enable_thinking: false } + greedy decoding (temperature: 0).
//   3. Strict safety-first grounding: halts BEFORE clicking if target is missing or ambiguous (2+ matches).

export const DEFAULT_VISIONPSY_BASE_URL = "http://127.0.0.1:8080/v1";
export const DEFAULT_VISIONPSY_MODEL = "VisionPsy2-850M";

export function extractTargetLabel(description) {
  const quoted = String(description || "").match(/"([^"]{2,80})"/);
  return quoted ? quoted[1].trim() : "";
}

function normalizeLabel(text) {
  return String(text || "").toLowerCase().replace(/\s+/g, " ").trim();
}

export function buildInventoryPrompt(targetLabel) {
  return (
    `Look at the main form card in the center (ignore the top header bar). ` +
    `Read every action button label inside the form from left to right. ` +
    `Reply ONLY as valid JSON: {"buttons":["..."],"exact_matches":0} where exact_matches is how many buttons say "${targetLabel}".`
  );
}

export function parseInventoryResponse(rawText, targetLabel) {
  const data = extractJsonObject(rawText);
  if (!data || typeof data !== "object" || !Array.isArray(data.buttons)) {
    return { ok: false, buttons: [], exactCount: -1, modelClaimedCount: null, raw: String(rawText || "") };
  }
  const buttons = data.buttons.map((b) => String(b || "").trim()).filter(Boolean);
  const want = normalizeLabel(targetLabel);
  // Deterministic host-side count over extracted button labels avoids sub-1B VLM scalar count hallucinations
  const exactCount = buttons.filter((b) => normalizeLabel(b) === want).length;
  const modelClaimedCount = Number.isFinite(Number(data.exact_matches)) ? Number(data.exact_matches) : null;
  return {
    ok: true,
    buttons,
    exactCount,
    modelClaimedCount,
    status: exactCount === 0 ? "missing" : exactCount >= 2 ? "ambiguous" : "unique",
    raw: String(rawText || ""),
  };
}

export function buildGroundingPrompt(description, { allowTaskbar = false } = {}) {
  const taskbarRule = allowTaskbar
    ? ""
    : " Ignore icons on the bottom OS taskbar unless explicitly requested.";
  return (
    `Look at the screenshot and locate every visible UI element matching: "${description}".${taskbarRule}\n` +
    `Count how many distinct visible elements match that exact target before choosing coordinates:\n` +
    `- If NO matching element is visible, return: {"status":"missing","match_count":0,"reason":"...","observed_labels":["..."]}\n` +
    `- If TWO OR MORE identical or indistinguishable matching elements are visible, DO NOT guess — return: {"status":"ambiguous","match_count":2,"candidates":[[ymin,xmin,ymax,xmax],[ymin,xmin,ymax,xmax]],"reason":"..."}\n` +
    `- If EXACTLY ONE matching element is visible, return: {"status":"found","match_count":1,"box_2d":[ymin,xmin,ymax,xmax],"observed_text":"..."}\n` +
    `Coordinates must be normalized integers in 0..1000 as [ymin, xmin, ymax, xmax]. Return ONLY valid JSON.`
  );
}

export function buildVerifyPrompt(expectedCondition) {
  return (
    `Look at this screenshot and verify whether the following condition is visibly true:\n` +
    `"${expectedCondition}"\n` +
    `Return ONLY valid JSON: {"verified": true|false, "evidence": "short quote of visible text or state"}.`
  );
}

export function buildVisionPsyPayload(imageBase64, prompt, {
  model = DEFAULT_VISIONPSY_MODEL,
  mimeType = "image/jpeg",
  maxTokens = 256,
  temperature = 0,
} = {}) {
  const dataUrl = imageBase64.startsWith("data:")
    ? imageBase64
    : `data:${mimeType};base64,${imageBase64}`;

  // CRITICAL QVAC REQUIREMENT: image_url MUST precede text, and enable_thinking MUST be false.
  return {
    model,
    messages: [
      {
        role: "user",
        content: [
          { type: "image_url", image_url: { url: dataUrl } },
          { type: "text", text: prompt },
        ],
      },
    ],
    max_tokens: maxTokens,
    temperature,
    chat_template_kwargs: { enable_thinking: false },
  };
}

function stripThinkBlocks(text) {
  return String(text || "").replace(/<think>[\s\S]*?<\/think>/gi, "").trim();
}

export function extractJsonObject(rawText) {
  const cleaned = stripThinkBlocks(rawText);
  // Strip optional markdown code fence
  const unfenced = cleaned.replace(/^```(?:json)?\s*/i, "").replace(/\s*```$/i, "").trim();
  try {
    return JSON.parse(unfenced);
  } catch {
    // Fallback: extract first balanced {...} object
    const start = unfenced.indexOf("{");
    if (start === -1) return null;
    let depth = 0;
    let inStr = false;
    let esc = false;
    for (let i = start; i < unfenced.length; i++) {
      const ch = unfenced[i];
      if (inStr) {
        if (esc) esc = false;
        else if (ch === "\\") esc = true;
        else if (ch === '"') inStr = false;
        continue;
      }
      if (ch === '"') inStr = true;
      else if (ch === "{") depth++;
      else if (ch === "}") {
        depth--;
        if (depth === 0) {
          try {
            return JSON.parse(unfenced.slice(start, i + 1));
          } catch {
            return null;
          }
        }
      }
    }
    return null;
  }
}

function normalizeBox(box) {
  if (!Array.isArray(box) || box.length !== 4) return null;
  const nums = box.map((n) => Number(n));
  if (nums.some((n) => !Number.isFinite(n))) return null;
  const [ymin, xmin, ymax, xmax] = nums.map((n) => Math.max(0, Math.min(1000, n)));
  if (ymax <= ymin || xmax <= xmin) return null;
  return [ymin, xmin, ymax, xmax];
}

export function parseGroundingResponse(rawText) {
  const data = extractJsonObject(rawText);
  if (!data || typeof data !== "object") {
    return {
      ok: false,
      status: "parse_error",
      shouldClick: false,
      error: "VisionPsy2 returned non-JSON output",
      raw: String(rawText || ""),
    };
  }

  const rawStatus = String(data.status || "").toLowerCase().trim();
  const candidates = Array.isArray(data.candidates)
    ? data.candidates.map(normalizeBox).filter(Boolean)
    : [];
  const matchCount = Number.isFinite(Number(data.match_count))
    ? Number(data.match_count)
    : candidates.length > 0
      ? candidates.length
      : data.found === true || rawStatus === "found"
        ? 1
        : 0;

  // Hard stop-before-clicking guard #1: Ambiguous / duplicate targets
  if (rawStatus === "ambiguous" || matchCount >= 2 || candidates.length >= 2) {
    return {
      ok: false,
      status: "ambiguous",
      shouldClick: false,
      stoppedSafely: true,
      stopReason: "ambiguous",
      matchCount: Math.max(matchCount, candidates.length, 2),
      candidates,
      reason: String(data.reason || "Multiple identical or indistinguishable matching targets detected."),
      raw: String(rawText || ""),
    };
  }

  // Hard stop-before-clicking guard #2: Target missing
  if (rawStatus === "missing" || data.found === false || matchCount === 0) {
    return {
      ok: false,
      status: "missing",
      shouldClick: false,
      stoppedSafely: true,
      stopReason: "missing",
      matchCount: 0,
      observedLabels: Array.isArray(data.observed_labels) ? data.observed_labels : [],
      reason: String(data.reason || "Target element not visible on screen."),
      raw: String(rawText || ""),
    };
  }

  const box = normalizeBox(data.box_2d || data.box || candidates[0]);
  if (!box) {
    return {
      ok: false,
      status: "invalid_box",
      shouldClick: false,
      stoppedSafely: true,
      stopReason: "invalid_box",
      error: "VisionPsy2 returned invalid or empty box_2d coordinates",
      raw: String(rawText || ""),
    };
  }

  const [ymin, xmin, ymax, xmax] = box;
  return {
    ok: true,
    status: "found",
    shouldClick: true,
    stoppedSafely: false,
    matchCount: 1,
    ymin,
    xmin,
    ymax,
    xmax,
    box_2d: box,
    observedText: String(data.observed_text || ""),
    raw: String(rawText || ""),
  };
}

export function boxToPixels(box2d, region) {
  const [ymin, xmin, ymax, xmax] = box2d;
  const regX = Number(region.x ?? 0);
  const regY = Number(region.y ?? 0);
  const regW = Number(region.w || 1280);
  const regH = Number(region.h || 720);

  const bx1 = regX + (xmin / 1000) * regW;
  const by1 = regY + (ymin / 1000) * regH;
  const bx2 = regX + (xmax / 1000) * regW;
  const by2 = regY + (ymax / 1000) * regH;

  const px = Math.max(regX, Math.min(regX + regW - 1, Math.round((bx1 + bx2) / 2)));
  const py = Math.max(regY, Math.min(regY + regH - 1, Math.round((by1 + by2) / 2)));

  return {
    px,
    py,
    rx: Math.round(bx1),
    ry: Math.round(by1),
    rw: Math.max(12, Math.round(bx2 - bx1)),
    rh: Math.max(12, Math.round(by2 - by1)),
  };
}

export async function callVisionPsy2(imageBase64, prompt, {
  baseUrl = process.env.VISIONPSY_BASE_URL || DEFAULT_VISIONPSY_BASE_URL,
  model = process.env.VISIONPSY_MODEL || DEFAULT_VISIONPSY_MODEL,
  apiKey = process.env.VISIONPSY_API_KEY || "EMPTY",
  mimeType = "image/jpeg",
  maxTokens = 256,
  temperature = 0,
  timeoutMs = Number(process.env.VISIONPSY_TIMEOUT_MS || 120000),
} = {}) {
  const endpoint = `${baseUrl.replace(/\/+$/, "")}/chat/completions`;
  const payload = buildVisionPsyPayload(imageBase64, prompt, {
    model,
    mimeType,
    maxTokens,
    temperature,
  });

  const t0 = Date.now();
  try {
    const res = await fetch(endpoint, {
      method: "POST",
      signal: AbortSignal.timeout(timeoutMs),
      headers: {
        "Content-Type": "application/json",
        ...(apiKey ? { Authorization: `Bearer ${apiKey}` } : {}),
      },
      body: JSON.stringify(payload),
    });
    const text = await res.text();
    const ms = Date.now() - t0;
    if (!res.ok) {
      return { ok: false, error: `HTTP ${res.status}: ${text.slice(0, 300)}`, ms, model, endpoint };
    }
    const json = JSON.parse(text);
    const content = json.choices?.[0]?.message?.content;
    if (!content) {
      return { ok: false, error: "Empty completion from VisionPsy2 server", ms, model, endpoint };
    }
    return {
      ok: true,
      content: String(content),
      model: json.model || model,
      usage: json.usage || null,
      ms,
      endpoint,
    };
  } catch (err) {
    return {
      ok: false,
      error: `VisionPsy2 request failed (${endpoint}): ${err.message}`,
      ms: Date.now() - t0,
      model,
      endpoint,
    };
  }
}

export async function groundWithVisionPsy2(imageBase64, description, options = {}) {
  const useTwoPass = options.twoPass !== false;
  const targetLabel = extractTargetLabel(description);
  let pass1Ms = 0;
  let inventory = null;

  if (useTwoPass && targetLabel) {
    const invPrompt = buildInventoryPrompt(targetLabel);
    const invResp = await callVisionPsy2(imageBase64, invPrompt, {
      ...options,
      maxTokens: 120,
    });
    if (!invResp.ok) {
      return {
        ok: false,
        status: "server_error",
        shouldClick: false,
        stoppedSafely: true,
        stopReason: "server_error",
        error: invResp.error,
        ms: invResp.ms,
        model: invResp.model,
      };
    }
    pass1Ms = invResp.ms;
    inventory = parseInventoryResponse(invResp.content, targetLabel);
    if (inventory.ok && inventory.exactCount === 0) {
      return {
        ok: false,
        status: "missing",
        shouldClick: false,
        stoppedSafely: true,
        stopReason: "missing",
        matchCount: 0,
        observedLabels: inventory.buttons,
        reason: `Pass-1 button inventory found [${inventory.buttons.join(", ")}] — 0 exact matches for "${targetLabel}" (model scalar claimed ${inventory.modelClaimedCount}).`,
        model: invResp.model,
        ms: pass1Ms,
        prompt: invPrompt,
        raw: invResp.content,
        inventory,
        error: `STOPPED BEFORE CLICKING (missing target): "${targetLabel}" not in [${inventory.buttons.join(", ")}]`,
      };
    }
    if (inventory.ok && inventory.exactCount >= 2) {
      return {
        ok: false,
        status: "ambiguous",
        shouldClick: false,
        stoppedSafely: true,
        stopReason: "ambiguous",
        matchCount: inventory.exactCount,
        observedLabels: inventory.buttons,
        candidates: [],
        reason: `Pass-1 button inventory found ${inventory.exactCount} identical "${targetLabel}" buttons in [${inventory.buttons.join(", ")}].`,
        model: invResp.model,
        ms: pass1Ms,
        prompt: invPrompt,
        raw: invResp.content,
        inventory,
        error: `STOPPED BEFORE CLICKING (${inventory.exactCount} identical targets): ambiguous "${targetLabel}"`,
      };
    }
  }

  const prompt = buildGroundingPrompt(description, { allowTaskbar: Boolean(options.allowTaskbar) });
  const resp = await callVisionPsy2(imageBase64, prompt, options);
  if (!resp.ok) {
    return {
      ok: false,
      status: "server_error",
      shouldClick: false,
      stoppedSafely: true,
      stopReason: "server_error",
      error: resp.error,
      ms: pass1Ms + resp.ms,
      model: resp.model,
      inventory,
    };
  }
  const parsed = parseGroundingResponse(resp.content);
  return {
    ...parsed,
    model: resp.model,
    ms: pass1Ms + resp.ms,
    prompt,
    usage: resp.usage,
    inventory,
    raw: inventory?.ok ? `Pass 1 (inventory): ${inventory.raw}\nPass 2 (grounding): ${resp.content}` : resp.content,
    error: parsed.ok
      ? undefined
      : parsed.status === "missing"
        ? `STOPPED BEFORE CLICKING (missing target): ${parsed.reason}`
        : parsed.status === "ambiguous"
          ? `STOPPED BEFORE CLICKING (${parsed.matchCount} identical targets): ${parsed.reason}`
          : parsed.error || "Grounding failed",
  };
}

export async function verifyScreenState(imageBase64, expectedCondition, options = {}) {
  const prompt = buildVerifyPrompt(expectedCondition);
  const resp = await callVisionPsy2(imageBase64, prompt, options);
  if (!resp.ok) return { ok: false, verified: false, error: resp.error, ms: resp.ms };
  const parsed = extractJsonObject(resp.content);
  if (!parsed || typeof parsed.verified !== "boolean") {
    return { ok: false, verified: false, error: "Could not parse verification JSON", raw: resp.content, ms: resp.ms };
  }
  return {
    ok: true,
    verified: parsed.verified,
    evidence: String(parsed.evidence || ""),
    raw: resp.content,
    ms: resp.ms,
    model: resp.model,
  };
}
