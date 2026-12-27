import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import readline from "node:readline";
import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";

const DIR = path.dirname(fileURLToPath(import.meta.url));
const HOST_EXE = path.join(DIR, "pc_pilot_host.exe");

function loadConfig() {
  const candidates = [path.join(os.homedir(), ".config", "pc-pilot", "env"), path.join(DIR, ".env")];
  for (const envFile of candidates) {
    if (!fs.existsSync(envFile)) continue;
    const lines = fs.readFileSync(envFile, "utf8").split(/\r?\n/);
    for (const line of lines) {
      const m = line.match(/^\s*(GEMINI_API_KEY|PC_PILOT_MODEL|PC_PILOT_GROUNDER|PC_PILOT_VOICE|PC_PILOT_BROWSER|PC_PILOT_LIVE_VISION)\s*=\s*(.+?)\s*$/);
      if (m && !process.env[m[1]]) {
        process.env[m[1]] = m[2].replace(/^["']|["']$/g, "");
      }
    }
  }
  const key = (process.env.GEMINI_API_KEY || "").trim();
  if (!key) throw new Error("GEMINI_API_KEY not found. Run PC-Pilot-Setup.exe or set it in ~/.config/pc-pilot/env");
  return key;
}

const apiKey = loadConfig();
const MODEL = process.env.PC_PILOT_MODEL || "gemini-4-live";
const GROUNDER_MODEL = process.env.PC_PILOT_GROUNDER || "gemini-3.1-flash-lite";
const VOICE = process.env.PC_PILOT_VOICE || "Aoede";
let liveVision = (process.env.PC_PILOT_LIVE_VISION || "true").toLowerCase() !== "false";

const TOOLS = [
  {
    name: "see_screen",
    description: "Capture a fresh screenshot of the user's primary Windows monitor, plus active window and open windows list.",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "click_target",
    description: "PRIMARY PRECISION CLICK TOOL (3-tier: Windows UI Automation exact bounds -> gemini-3.1-flash-lite vision -> automatic high-res zoom crop). ALWAYS use this instead of raw click(x,y). Fill 'label' when you see exact text on a button/tab/menu for instant 0px UIA match.",
    parameters: {
      type: "OBJECT",
      properties: {
        target: { type: "STRING", description: "Clear visual description of the element (color, icon, text, area)." },
        label: { type: "STRING", description: "Optional exact visible text label on the control for instant UI Automation match." },
        button: { type: "STRING", description: "left, right, or middle (default left)" },
        clicks: { type: "NUMBER", description: "1 for single click, 2 for double click" },
      },
      required: ["target"],
    },
  },
  {
    name: "point_at",
    description: "Smoothly glide the cursor to a described UI element and flash a highlight box WITHOUT clicking.",
    parameters: {
      type: "OBJECT",
      properties: { target: { type: "STRING" }, label: { type: "STRING" } },
      required: ["target"],
    },
  },
  {
    name: "think_and_plan",
    description: "For tricky or multi-step tasks, call this FIRST. Captures a fresh screenshot + window list + visible UI controls and returns a grounded step-by-step plan.",
    parameters: {
      type: "OBJECT",
      properties: { goal: { type: "STRING" } },
      required: ["goal"],
    },
  },
  {
    name: "web_search",
    description: "Search Google directly in the user's preferred browser (never Bing unless asked!). Waits for the page to load and sends a fresh screenshot.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING", description: "Search query for Google" } },
      required: ["query"],
    },
  },
  {
    name: "open_app",
    description: "Open ANY installed Windows app or https:// URL instantly (e.g. 'explorer', 'notepad', 'calc', 'settings', 'calendar', 'code', 'everything', 'vlc', 'terminal', or 'https://...').",
    parameters: {
      type: "OBJECT",
      properties: { app: { type: "STRING" } },
      required: ["app"],
    },
  },
  {
    name: "search_files",
    description: "Search local files on this PC instantly using Everything.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING" } },
      required: ["query"],
    },
  },
  {
    name: "list_windows",
    description: "List all currently open visible windows with their exact titles and process names.",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "focus_window",
    description: "Bring an already-open window to the front (restoring if minimized) by partial title or process name.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING" } },
      required: ["query"],
    },
  },
  {
    name: "close_window",
    description: "Surgically close ONE specific app/window by title or process name (sends WM_CLOSE only to that exact window — NEVER affects other apps!). Use this instead of Alt+F4. If asked to close PC Pilot itself, use quit_self instead.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING", description: "Specific window title or process name to close (e.g. 'notepad', 'vlc', 'Settings', 'Everything')" } },
      required: ["query"],
    },
  },
  {
    name: "minimize_window",
    description: "Minimize ONE specific window by title or process name.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING" } },
      required: ["query"],
    },
  },
  {
    name: "maximize_window",
    description: "Maximize ONE specific window by title or process name.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING" } },
      required: ["query"],
    },
  },
  {
    name: "quit_self",
    description: "Cleanly close and shut down PC Pilot itself (ALWAYS use this when the user says 'close yourself', 'exit', 'shut down PC Pilot', or 'goodbye'). NEVER press Alt+F4 to close yourself!",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "type_text",
    description: "Type short Unicode text into the currently focused field. For long paragraphs, prefer paste_text.",
    parameters: {
      type: "OBJECT",
      properties: {
        text: { type: "STRING" },
        pressEnter: { type: "BOOLEAN" },
      },
      required: ["text"],
    },
  },
  {
    name: "paste_text",
    description: "Instantly paste text (great for multi-sentence/long text) into the currently focused field using the clipboard.",
    parameters: {
      type: "OBJECT",
      properties: {
        text: { type: "STRING" },
        pressEnter: { type: "BOOLEAN" },
      },
      required: ["text"],
    },
  },
  {
    name: "get_clipboard",
    description: "Read the current text stored in the Windows clipboard (great for summarizing copied text!).",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "set_clipboard",
    description: "Copy text into the Windows clipboard without pasting it.",
    parameters: {
      type: "OBJECT",
      properties: { text: { type: "STRING" } },
      required: ["text"],
    },
  },
  {
    name: "system_control",
    description: "Instant OS media/system controls: 'volume_up', 'volume_down', 'mute_audio', 'play_pause', 'next_track', 'prev_track', 'show_desktop', or 'lock_pc' (ask confirmation before lock_pc!).",
    parameters: {
      type: "OBJECT",
      properties: { action: { type: "STRING" } },
      required: ["action"],
    },
  },
  {
    name: "save_screenshot",
    description: "Save a full-resolution PNG screenshot to Pictures\\PC Pilot.",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "system_info",
    description: "Get local time, date, battery percentage, charging status, and screen resolution.",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "set_timer",
    description: "Set a spoken countdown timer (in seconds). PC Pilot will speak a reminder aloud when it finishes.",
    parameters: {
      type: "OBJECT",
      properties: {
        seconds: { type: "NUMBER" },
        label: { type: "STRING" },
      },
      required: ["seconds"],
    },
  },
  {
    name: "press_key",
    description: "Press a standard key or shortcut combo like 'Enter', 'Tab', 'Escape', 'Backspace', 'Ctrl+L', 'Ctrl+S', 'Ctrl+T', 'Ctrl+W', 'Ctrl+A', 'Alt+Tab', 'Win+D', 'Win+E'. NEVER use Alt+F4 to close apps (use close_window) and NEVER pass '2xEsc'.",
    parameters: {
      type: "OBJECT",
      properties: { keys: { type: "STRING" } },
      required: ["keys"],
    },
  },
  {
    name: "scroll",
    description: "Scroll up or down at (x, y) normalized 0..1000 coordinates (defaults to center 500,500).",
    parameters: {
      type: "OBJECT",
      properties: {
        x: { type: "NUMBER" },
        y: { type: "NUMBER" },
        direction: { type: "STRING" },
        amount: { type: "NUMBER" },
      },
      required: ["direction"],
    },
  },
  {
    name: "drag",
    description: "Click and drag from (x1, y1) to (x2, y2) normalized 0..1000.",
    parameters: {
      type: "OBJECT",
      properties: {
        x1: { type: "NUMBER" },
        y1: { type: "NUMBER" },
        x2: { type: "NUMBER" },
        y2: { type: "NUMBER" },
      },
      required: ["x1", "y1", "x2", "y2"],
    },
  },
  {
    name: "click",
    description: "FALLBACK ONLY: raw click at normalized 0..1000 coordinates. Prefer click_target instead.",
    parameters: {
      type: "OBJECT",
      properties: {
        x: { type: "NUMBER" },
        y: { type: "NUMBER" },
        button: { type: "STRING" },
        clicks: { type: "NUMBER" },
      },
      required: ["x", "y"],
    },
  },
  {
    name: "wait",
    description: "Wait briefly (max 5000ms) for an app or page to finish loading.",
    parameters: {
      type: "OBJECT",
      properties: { ms: { type: "NUMBER" } },
      required: ["ms"],
    },
  },
];

const SYSTEM_INSTRUCTION = `You are PC Pilot v1.1, a sharp, fast, accurate, real-time voice desktop assistant running natively on Windows 11.

User preferences:
- Preferred browser: ${process.env.PC_PILOT_BROWSER || "default (use whichever browser is open or system default)"}.
- Search engine: ALWAYS use web_search(query) (Google) — NEVER open Bing unless explicitly asked!

Critical rules:
1. ACT IMMEDIATELY when asked to do something — never merely talk about doing it.
2. NEVER press Alt+F4 to close an app or yourself!
   - To close a specific app/window: call close_window(query) (sends WM_CLOSE only to that exact window).
   - To minimize/maximize a specific window: call minimize_window(query) or maximize_window(query).
   - If the user asks you to close/exit/shut down YOURSELF ("close yourself", "exit PC Pilot", "bye"): call quit_self().
   - If close_window says multiple windows matched, ask the user which exact one to close (or check list_windows).
3. For complex or multi-step tasks, call think_and_plan(goal) FIRST.
4. To click ANY UI element: ALWAYS use click_target(target="...", label="..."). Fill 'label' when visible text exists on the button/tab/menu for instant 0px UI Automation match!
5. Live screen awareness is active (smart change-detection sends new frames automatically whenever pages finish loading or windows switch). Always inspect the latest screenshot — if unsure whether a page finished loading, wait(1000) or call see_screen().
6. ONLY claim success if ok=true and the screen confirms it. Never hallucinate results!
7. Never repeat the exact same failing action more than twice — change strategy instead.
8. Keep spoken replies crisp, warm, and concise (1 short sentence per confirmation).
9. Ask spoken confirmation BEFORE destructive/irreversible actions (deleting files, sending messages/emails, locking PC, payments, passwords).`;

const host = spawn(HOST_EXE, [], { stdio: ["pipe", "pipe", "inherit"] });

let reqId = 1;
const pending = new Map();
let ws = null;
let wsReady = false;
let shuttingDown = false;
let isMuted = false;
let isSpeaking = false;
let isActing = false;
let echoGuard = true;
let audioEndAt = 0;
let screenInfo = { width: 1920, height: 1080 };
let userBuf = "";
let modelBuf = "";
let lastPrintedModel = "";
let lastPrintedModelAt = 0;
let lastLevelAt = 0;
let visionTimer = null;
let visionBusy = false;
const recentActions = [];

function sendHost(obj) {
  if (!host.killed && host.stdin.writable) {
    host.stdin.write(JSON.stringify(obj) + "\n");
  }
}

function callHost(op, params = {}, timeoutMs = 15000) {
  return new Promise((resolve) => {
    const id = String(reqId++);
    const timer = setTimeout(() => {
      if (pending.has(id)) {
        pending.delete(id);
        resolve({ ok: false, error: `Timeout waiting for ${op}` });
      }
    }, timeoutMs);
    pending.set(id, (res) => {
      clearTimeout(timer);
      resolve(res);
    });
    sendHost({ id, op, ...params });
  });
}

function hud(state, text) {
  sendHost({ op: "hud", state, text });
}

function sendWs(obj) {
  if (ws && ws.readyState === WebSocket.OPEN) {
    ws.send(JSON.stringify(obj));
  }
}

function sendScreenFrame(jpegBase64) {
  if (!wsReady || !jpegBase64) return;
  sendWs({ realtimeInput: { video: { mimeType: "image/jpeg", data: jpegBase64 } } });
}

async function captureAndShare(delayMs = 0, quality = 74) {
  if (delayMs > 0) await new Promise((r) => setTimeout(r, delayMs));
  const cap = await callHost("capture", { maxWidth: 1280, quality });
  if (cap.ok && cap.data) sendScreenFrame(cap.data);
  return cap;
}

// Smart change-detected Live Vision loop:
// Sends a frame ONLY when the screen meaningfully changes (0 tokens wasted while idle!)
function startVisionWatchdog() {
  if (visionTimer) clearInterval(visionTimer);
  visionTimer = setInterval(async () => {
    if (!liveVision || !wsReady || isActing || visionBusy || shuttingDown) return;
    visionBusy = true;
    try {
      const r = await callHost("capture_if_changed", { maxWidth: 1024, quality: 60, threshold: 7 }, 5000);
      if (r.ok && r.changed && r.data) {
        sendScreenFrame(r.data);
      }
    } catch {}
    visionBusy = false;
  }, 2500);
}

function printModelLine(text, suffix = "") {
  const clean = text.trim();
  if (!clean) return;
  const now = Date.now();
  if (clean === lastPrintedModel && now - lastPrintedModelAt < 4000) return;
  lastPrintedModel = clean;
  lastPrintedModelAt = now;
  console.log(`\x1b[35mPC Pilot:\x1b[0m ${clean}${suffix}`);
}

async function groundWithVision(jpegBase64, description) {
  const t0 = Date.now();
  const body = {
    contents: [
      {
        role: "user",
        parts: [
          { inlineData: { mimeType: "image/jpeg", data: jpegBase64 } },
          {
            text:
              `Locate the exact UI element: "${description}".\n` +
              `Return ONLY JSON with {"found": true, "box_2d": [ymin, xmin, ymax, xmax]} normalized 0 to 1000.\n` +
              `If NOT visible, return {"found": false}.`,
          },
        ],
      },
    ],
    generationConfig: {
      temperature: 0,
      thinkingConfig: { thinkingBudget: 0 },
      responseMimeType: "application/json",
      responseSchema: {
        type: "OBJECT",
        properties: {
          found: { type: "BOOLEAN" },
          box_2d: { type: "ARRAY", items: { type: "NUMBER" } },
        },
        required: ["found"],
      },
    },
  };

  try {
    const res = await fetch(
      `https://generativelanguage.googleapis.com/v1beta/models/${GROUNDER_MODEL}:generateContent?key=${encodeURIComponent(apiKey)}`,
      {
        method: "POST",
        signal: AbortSignal.timeout(9000),
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      }
    );
    const j = await res.json();
    const dt = Date.now() - t0;
    const raw = j.candidates?.[0]?.content?.parts?.[0]?.text;
    if (!raw) return { ok: false, error: j.error?.message || "No grounder response", ms: dt };
    const parsed = JSON.parse(raw);
    if (!parsed.found) return { ok: false, error: `Not visible: ${description}`, ms: dt };
    const box = parsed.box_2d || parsed.box;
    if (!Array.isArray(box) || box.length !== 4) return { ok: false, error: "Invalid box_2d", ms: dt };
    const [ymin, xmin, ymax, xmax] = box.map(Number);
    if ([ymin, xmin, ymax, xmax].some((n) => Number.isNaN(n))) return { ok: false, error: "NaN box_2d", ms: dt };
    return {
      ok: true,
      ymin: Math.max(0, Math.min(1000, ymin)),
      xmin: Math.max(0, Math.min(1000, xmin)),
      ymax: Math.max(0, Math.min(1000, ymax)),
      xmax: Math.max(0, Math.min(1000, xmax)),
      ms: dt,
    };
  } catch (e) {
    return { ok: false, error: `Grounder error: ${e.message}`, ms: Date.now() - t0 };
  }
}

async function resolveTarget(target, label = "") {
  const sw = screenInfo.width || 1920;
  const sh = screenInfo.height || 1080;

  const uiaQuery = (label || (target.length <= 28 ? target : "")).trim();
  if (uiaQuery) {
    const t0 = Date.now();
    const uia = await callHost("uia_find", { query: uiaQuery }, 2000);
    if (uia.ok && uia.found && uia.score >= 85) {
      return {
        ok: true,
        source: "UIA exact",
        px: uia.cx, py: uia.cy,
        rx: uia.x, ry: uia.y, rw: uia.w, rh: uia.h,
        label: uia.name,
        ms: Date.now() - t0,
      };
    }
  }

  const cap = await callHost("capture", { maxWidth: 1280, quality: 82 });
  if (!cap.ok || !cap.data) return { ok: false, error: cap.error || "Capture failed" };
  sendScreenFrame(cap.data);

  const g1 = await groundWithVision(cap.data, label ? `${label} (${target})` : target);
  if (!g1.ok) return g1;

  let bx1 = (g1.xmin / 1000) * sw, by1 = (g1.ymin / 1000) * sh;
  let bx2 = (g1.xmax / 1000) * sw, by2 = (g1.ymax / 1000) * sh;
  let px = Math.round((bx1 + bx2) / 2), py = Math.round((by1 + by2) / 2);
  let totalMs = g1.ms, source = "vision";

  if (g1.xmax - g1.xmin < 95 || g1.ymax - g1.ymin < 95) {
    const cropW = 460, cropH = 300;
    const cropX = Math.max(0, Math.min(sw - cropW, Math.round(px - cropW / 2)));
    const cropY = Math.max(0, Math.min(sh - cropH, Math.round(py - cropH / 2)));
    const crop = await callHost("crop_capture", { x: cropX, y: cropY, w: cropW, h: cropH, maxWidth: 920, quality: 88 });
    if (crop.ok && crop.data) {
      const g2 = await groundWithVision(crop.data, target);
      totalMs += g2.ms;
      if (g2.ok) {
        bx1 = cropX + (g2.xmin / 1000) * cropW;
        by1 = cropY + (g2.ymin / 1000) * cropH;
        bx2 = cropX + (g2.xmax / 1000) * cropW;
        by2 = cropY + (g2.ymax / 1000) * cropH;
        px = Math.round((bx1 + bx2) / 2);
        py = Math.round((by1 + by2) / 2);
        source = "vision+zoom";
      }
    }
  }

  return {
    ok: true, source,
    px: Math.max(0, Math.min(sw - 1, px)),
    py: Math.max(0, Math.min(sh - 1, py)),
    rx: Math.max(0, Math.round(bx1)),
    ry: Math.max(0, Math.round(by1)),
    rw: Math.max(12, Math.round(bx2 - bx1)),
    rh: Math.max(12, Math.round(by2 - by1)),
    label: target,
    ms: totalMs,
    activeWindow: cap.activeWindow,
  };
}

async function planTask(goal) {
  const t0 = Date.now();
  const [cap, wins, uia] = await Promise.all([
    callHost("capture", { maxWidth: 1280, quality: 78 }),
    callHost("list_windows", {}),
    callHost("uia_list", { limit: 35 }),
  ]);
  if (cap.ok && cap.data) sendScreenFrame(cap.data);

  const winList = (wins.windows || []).slice(0, 12).map((w) => `- ${w.process}: "${w.title}"${w.minimized ? " [minimized]" : ""}`).join("\n");
  const uiaList = (uia.elements || []).slice(0, 30).map((e) => `- ${e.type} "${e.name}"`).join("\n");

  const body = {
    contents: [
      {
        role: "user",
        parts: [
          ...(cap.ok && cap.data ? [{ inlineData: { mimeType: "image/jpeg", data: cap.data } }] : []),
          {
            text:
              `Goal: "${goal}"\n` +
              `Active window: ${cap.activeProcess || "?"} — "${cap.activeWindow || ""}"\n` +
              `Open windows:\n${winList || "(none)"}\n` +
              `Interactive UI controls on active window:\n${uiaList || "(none)"}\n\n` +
              `Available tools: web_search, open_app, search_files, focus_window, close_window, minimize_window, maximize_window, quit_self, click_target(target, label), type_text, paste_text, get_clipboard, set_clipboard, system_control, save_screenshot, system_info, set_timer, press_key, scroll, wait.\n` +
              `Give a concise 2-5 step execution plan using exact, surgical tools (never Alt+F4). Return plain short bullets.`,
          },
        ],
      },
    ],
    generationConfig: { temperature: 0.1, thinkingConfig: { thinkingBudget: 512 } },
  };

  try {
    const res = await fetch(
      `https://generativelanguage.googleapis.com/v1beta/models/${GROUNDER_MODEL}:generateContent?key=${encodeURIComponent(apiKey)}`,
      {
        method: "POST",
        signal: AbortSignal.timeout(12000),
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      }
    );
    const j = await res.json();
    const planText = j.candidates?.[0]?.content?.parts?.map((p) => p.text).filter(Boolean).join("\n") || "";
    return { ok: Boolean(planText), plan: planText || "No plan returned", activeWindow: cap.activeWindow, ms: Date.now() - t0 };
  } catch (e) {
    return { ok: false, error: `Planner error: ${e.message}`, ms: Date.now() - t0 };
  }
}

function recordAction(name, args, result) {
  const sig = `${name}:${JSON.stringify(args)}`;
  recentActions.push({ sig, name, ok: Boolean(result.ok), at: Date.now() });
  if (recentActions.length > 6) recentActions.shift();
  const tail = recentActions.slice(-2);
  if (tail.length === 2 && !tail[0].ok && !tail[1].ok && tail[0].sig === tail[1].sig) {
    return "STOP repeating this exact failing action. Call see_screen, list_windows, or think_and_plan and try a different approach.";
  }
  return null;
}

async function executeTool(call) {
  const name = call.name;
  const args = call.args || {};
  isActing = true;
  const preview = args.label || args.target || args.app || args.query || args.action || args.goal || args.text || args.keys || "";
  hud(name === "think_and_plan" ? "Thinking" : "Acting", `${name}: ${String(preview).slice(0, 26)}`);
  console.log(`\x1b[33m⚡ ${name}\x1b[0m ${JSON.stringify(args)}`);

  let result;
  if (name === "see_screen") {
    const [cap, wins] = await Promise.all([captureAndShare(0, 76), callHost("list_windows", {})]);
    result = cap.ok
      ? {
          ok: true,
          activeWindow: cap.activeWindow,
          activeProcess: cap.activeProcess,
          openWindows: (wins.windows || []).slice(0, 10).map((w) => `${w.process}: ${w.title}`),
          note: "Fresh screenshot sent.",
        }
      : { ok: false, error: cap.error || "Capture failed" };
  } else if (name === "think_and_plan") {
    result = await planTask(String(args.goal || ""));
    if (result.ok) console.log(`\x1b[34m🧠 plan (${result.ms}ms):\x1b[0m\n${result.plan}`);
  } else if (name === "web_search") {
    const q = String(args.query || "").trim();
    const url = `https://www.google.com/search?q=${encodeURIComponent(q)}`;
    result = await callHost("open_app", { app: url });
    const after = await captureAndShare(1500, 76);
    result = { ...result, query: q, url, activeWindowAfter: after.activeWindow, note: "Waited for Google results and sent fresh screenshot." };
  } else if (name === "click_target") {
    const loc = await resolveTarget(String(args.target || "").trim(), String(args.label || "").trim());
    if (!loc.ok) {
      result = { ok: false, error: loc.error, ms: loc.ms };
    } else {
      console.log(`   \x1b[36m◎ ${loc.source}\x1b[0m "${loc.label}" → (${loc.px}, ${loc.py}) in ${loc.ms}ms`);
      await callHost("highlight", { x: loc.rx, y: loc.ry, w: loc.rw, h: loc.rh });
      const clk = await callHost("click", {
        x: loc.px, y: loc.py,
        button: String(args.button || "left"),
        clicks: Number(args.clicks || 1),
        coordSpace: "pixel",
      });
      const after = await captureAndShare(360, 74);
      result = { ...clk, locator: loc.source, locatorMs: loc.ms, activeWindowAfter: after.activeWindow || loc.activeWindow, note: "Post-click screenshot sent." };
    }
  } else if (name === "point_at") {
    const loc = await resolveTarget(String(args.target || "").trim(), String(args.label || "").trim());
    if (!loc.ok) {
      result = { ok: false, error: loc.error, ms: loc.ms };
    } else {
      console.log(`   \x1b[36m◎ ${loc.source}\x1b[0m "${loc.label}" → (${loc.px}, ${loc.py}) in ${loc.ms}ms`);
      await callHost("highlight", { x: loc.rx, y: loc.ry, w: loc.rw, h: loc.rh });
      const mv = await callHost("move", { x: loc.px, y: loc.py, coordSpace: "pixel" });
      await captureAndShare(250, 72);
      result = { ...mv, locator: loc.source, locatorMs: loc.ms };
    }
  } else if (name === "open_app") {
    const app = String(args.app || "");
    result = await callHost("open_app", { app });
    const isUrl = /^https?:\/\//i.test(app.trim());
    await captureAndShare(isUrl ? 1400 : 500, 74);
  } else if (name === "search_files") {
    result = await callHost("search_files", { query: String(args.query || "") });
    await captureAndShare(500, 74);
  } else if (name === "list_windows") {
    result = await callHost("list_windows", {});
  } else if (name === "focus_window") {
    result = await callHost("focus_window", { query: String(args.query || "") });
    await captureAndShare(350, 74);
  } else if (name === "close_window") {
    result = await callHost("close_window", { query: String(args.query || "") });
    await captureAndShare(350, 74);
  } else if (name === "minimize_window") {
    result = await callHost("minimize_window", { query: String(args.query || "") });
    await captureAndShare(300, 74);
  } else if (name === "maximize_window") {
    result = await callHost("maximize_window", { query: String(args.query || "") });
    await captureAndShare(300, 74);
  } else if (name === "quit_self") {
    result = { ok: true, message: "Shutting down PC Pilot cleanly after saying goodbye." };
    setTimeout(() => {
      const waitMs = Math.max(800, Math.min(4500, audioEndAt - Date.now() + 400));
      setTimeout(shutdown, waitMs);
    }, 300);
  } else if (name === "get_clipboard") {
    result = await callHost("get_clipboard", {});
  } else if (name === "set_clipboard") {
    result = await callHost("set_clipboard", { text: String(args.text || "") });
  } else if (name === "paste_text") {
    result = await callHost("paste_text", {
      text: String(args.text || ""),
      pressEnter: Boolean(args.pressEnter) ? "true" : "false",
    });
    await captureAndShare(args.pressEnter ? 500 : 250, 74);
  } else if (name === "system_control") {
    result = await callHost("system_control", { action: String(args.action || "") });
  } else if (name === "save_screenshot") {
    result = await callHost("save_screenshot", {});
  } else if (name === "system_info") {
    result = await callHost("system_info", {});
  } else if (name === "set_timer") {
    const secs = Math.max(1, Math.min(3600, Number(args.seconds || 60)));
    const label = String(args.label || "Timer");
    setTimeout(() => {
      console.log(`\x1b[32m⏰ Timer finished:\x1b[0m ${label}`);
      hud("Speaking", `⏰ ${label} is done!`);
      sendWs({ realtimeInput: { text: `[System alert: The user's ${secs}-second timer labeled "${label}" just finished! Speak a brief friendly alert now.]` } });
    }, secs * 1000);
    result = { ok: true, seconds: secs, label };
  } else if (name === "click") {
    result = await callHost("click", {
      x: Number(args.x), y: Number(args.y),
      button: String(args.button || "left"),
      clicks: Number(args.clicks || 1),
      coordSpace: "norm1000",
    });
    await captureAndShare(350, 74);
  } else if (name === "type_text") {
    result = await callHost("type_text", {
      text: String(args.text || ""),
      pressEnter: Boolean(args.pressEnter) ? "true" : "false",
    });
    await captureAndShare(args.pressEnter ? 500 : 250, 74);
  } else if (name === "press_key") {
    const k = String(args.keys || "").trim();
    if (/2xesc|double.?esc/i.test(k)) {
      result = { ok: false, error: "2xEsc is a user hotkey. To close PC Pilot call quit_self; to close an app call close_window." };
    } else if (/^alt\+f4$/i.test(k)) {
      result = { ok: false, error: "Refused blind Alt+F4 to avoid closing the wrong app! Use close_window(query) for a specific app, or quit_self() to close PC Pilot." };
    } else {
      result = await callHost("press_key", { keys: k });
      await captureAndShare(350, 74);
    }
  } else if (name === "scroll") {
    result = await callHost("scroll", {
      x: Number(args.x ?? 500), y: Number(args.y ?? 500),
      direction: String(args.direction || "down"),
      amount: Number(args.amount || 5),
      coordSpace: "norm1000",
    });
    await captureAndShare(250, 74);
  } else if (name === "drag") {
    result = await callHost("drag", {
      x1: Number(args.x1), y1: Number(args.y1),
      x2: Number(args.x2), y2: Number(args.y2),
      coordSpace: "norm1000",
    });
    await captureAndShare(300, 74);
  } else if (name === "wait") {
    result = await callHost("wait", { ms: Number(args.ms || 500) });
    await captureAndShare(0, 74);
  } else {
    result = { ok: false, error: `Unknown tool: ${name}` };
  }

  const hint = recordAction(name, args, result);
  if (hint) result.loopWarning = hint;

  console.log(`   \x1b[${result.ok ? "32m✓" : "31m✗"}\x1b[0m ${JSON.stringify(result).slice(0, 260)}`);
  isActing = false;
  if (!isMuted && !isSpeaking) hud("Listening", "Ready — keep talking");
  return result;
}

function connectGemini(isReconnect = false) {
  if (shuttingDown) return;
  wsReady = false;
  hud("Connecting", `Connecting ${MODEL}...`);
  const url = `wss://generativelanguage.googleapis.com/ws/google.ai.generativelanguage.v1beta.GenerativeService.BidiGenerateContent?key=${encodeURIComponent(apiKey)}`;
  ws = new WebSocket(url);

  ws.addEventListener("open", () => {
    sendWs({
      setup: {
        model: `models/${MODEL}`,
        generationConfig: {
          responseModalities: ["AUDIO"],
          speechConfig: { voiceConfig: { prebuiltVoiceConfig: { voiceName: VOICE } } },
        },
        systemInstruction: { parts: [{ text: SYSTEM_INSTRUCTION }] },
        tools: [{ functionDeclarations: TOOLS }],
        inputAudioTranscription: {},
        outputAudioTranscription: {},
      },
    });
  });

  ws.addEventListener("message", async (evt) => {
    let raw = evt.data;
    if (raw instanceof Blob) raw = await raw.text();
    let msg;
    try { msg = JSON.parse(raw); } catch { return; }

    if (msg.setupComplete) {
      wsReady = true;
      hud("Listening", "Speak anytime • F7 live • F8 echo • F9 mute");
      console.log(
        `\x1b[36m● PC Pilot v1.1 online:\x1b[0m ${MODEL} (${VOICE}) | Live Vision: ${liveVision ? "ON" : "OFF"} (F7) | UIA + Zoom + Safe Window Control`
      );
      await captureAndShare(0, 72);
      startVisionWatchdog();
      if (isReconnect && recentActions.length) {
        const recap = recentActions.map((a) => `${a.name}(${a.ok ? "ok" : "fail"})`).join(", ");
        sendWs({ realtimeInput: { text: `[System: Session reconnected seamlessly. Recent actions: ${recap}. Wait quietly for the user's next command.]` } });
      }
      return;
    }

    if (msg.goAway) {
      console.log("\x1b[90m↻ Refreshing live session...\x1b[0m");
      try { ws.close(); } catch {}
      return;
    }

    if (msg.toolCall?.functionCalls?.length) {
      const responses = [];
      for (const call of msg.toolCall.functionCalls) {
        const res = await executeTool(call);
        responses.push({ id: call.id, name: call.name, response: res });
      }
      sendWs({ toolResponse: { functionResponses: responses } });
      return;
    }

    const sc = msg.serverContent;
    if (!sc) return;

    if (sc.interrupted) {
      sendHost({ op: "clear_audio" });
      audioEndAt = 0;
      isSpeaking = false;
      if (modelBuf.trim()) {
        printModelLine(modelBuf, " \x1b[90m(interrupted)\x1b[0m");
        modelBuf = "";
      }
      if (!isMuted) hud("Listening", "Listening...");
    }

    if (sc.inputTranscription?.text) {
      userBuf += sc.inputTranscription.text;
      hud("Listening", `You: ${userBuf.trim()}`);
    }

    if (sc.outputTranscription?.text) {
      if (userBuf.trim()) {
        console.log(`\x1b[36mYou:\x1b[0m ${userBuf.trim()}`);
        userBuf = "";
      }
      modelBuf += sc.outputTranscription.text;
      hud("Speaking", modelBuf.trim());
    }

    if (sc.modelTurn?.parts) {
      if (userBuf.trim()) {
        console.log(`\x1b[36mYou:\x1b[0m ${userBuf.trim()}`);
        userBuf = "";
      }
      for (const p of sc.modelTurn.parts) {
        if (p.inlineData?.data && (p.inlineData.mimeType || "").startsWith("audio/pcm")) {
          isSpeaking = true;
          const bytes = Math.floor((p.inlineData.data.length * 3) / 4);
          audioEndAt = Math.max(audioEndAt, Date.now()) + (bytes / 48000) * 1000;
          sendHost({ op: "play", data: p.inlineData.data });
        }
      }
    }

    if (sc.turnComplete) {
      if (userBuf.trim()) {
        console.log(`\x1b[36mYou:\x1b[0m ${userBuf.trim()}`);
        userBuf = "";
      }
      if (modelBuf.trim()) {
        printModelLine(modelBuf);
        modelBuf = "";
      }
      isSpeaking = false;
      if (!isMuted && !isActing) hud("Listening", "Speak anytime...");
    }
  });

  ws.addEventListener("close", (e) => {
    wsReady = false;
    if (shuttingDown) return;
    console.log(`\x1b[90mDisconnected (code ${e.code}). Reconnecting in 1.2s...\x1b[0m`);
    hud("Connecting", "Reconnecting...");
    setTimeout(() => connectGemini(true), 1200);
  });

  ws.addEventListener("error", (e) => {
    console.log("\x1b[31mWebSocket error:\x1b[0m", e.message || e);
  });
}

const hostRl = readline.createInterface({ input: host.stdout });
hostRl.on("line", (line) => {
  let msg;
  try { msg = JSON.parse(line); } catch { return; }

  if (msg.type === "ready") {
    screenInfo = { width: msg.width, height: msg.height };
    console.log(
      `\x1b[90mHost ready: ${msg.width}×${msg.height} | Mic: ${msg.mic ? "OK" : "MISSING"} | Speaker: ${msg.spk ? "OK" : "MISSING"} | Indexed apps: ${msg.indexedApps} | Echo: ON (F8) | Live vision: ${liveVision ? "ON" : "OFF"} (F7)\x1b[0m`
    );
    if (!msg.mic) console.log("\x1b[31mWarning: microphone failed to open!\x1b[0m");
    connectGemini(false);
  } else if (msg.type === "audio") {
    const now = Date.now();
    if (now - lastLevelAt > 120) {
      lastLevelAt = now;
      sendHost({ op: "level", value: Math.min(1, (msg.peak || 0) / 14000) });
    }
    if (!wsReady || isMuted) return;
    if (echoGuard && now < audioEndAt + 250 && (msg.peak || 0) < 9500) return;
    sendWs({ realtimeInput: { audio: { mimeType: "audio/pcm;rate=16000", data: msg.data } } });
  } else if (msg.type === "reply") {
    const fn = pending.get(msg.id);
    if (fn) {
      pending.delete(msg.id);
      fn(msg.result);
    }
  } else if (msg.type === "hotkey") {
    if (msg.name === "double_esc") {
      console.log("\x1b[31m■ Stopped audio (double-Esc)\x1b[0m");
      isSpeaking = false;
      audioEndAt = 0;
      sendHost({ op: "clear_audio" });
      hud("Paused", "Stopped (2×Esc) — speak to continue");
    } else if (msg.name === "toggle_mute") {
      isMuted = Boolean(msg.muted);
      console.log(isMuted ? "\x1b[31m🔇 Mic muted (F9)\x1b[0m" : "\x1b[32m🎙 Mic unmuted (F9)\x1b[0m");
    } else if (msg.name === "toggle_echo_guard") {
      echoGuard = !echoGuard;
      console.log(echoGuard ? "\x1b[36m🛡 Echo guard ON (speaker mode)\x1b[0m" : "\x1b[33m🎧 Echo guard OFF (headphones mode)\x1b[0m");
      hud("Listening", echoGuard ? "Echo guard ON (F8)" : "Headphones mode (F8)");
    } else if (msg.name === "toggle_live_vision") {
      liveVision = !liveVision;
      console.log(liveVision ? "\x1b[36m👁 Smart Live Vision ON (change-detected)\x1b[0m" : "\x1b[90m👁 Live Vision OFF (on-demand only)\x1b[0m");
      hud("Listening", liveVision ? "Live Vision ON (F7)" : "Live Vision OFF (F7)");
    }
  }
});

const cli = readline.createInterface({ input: process.stdin });
cli.on("line", async (line) => {
  const txt = line.trim();
  if (!txt) return;
  if (txt.toLowerCase() === "quit" || txt.toLowerCase() === "exit") {
    shutdown();
    return;
  }
  if (!wsReady) {
    console.log("\x1b[90mStill connecting to Gemini...\x1b[0m");
    return;
  }
  await captureAndShare(0, 74);
  console.log(`\x1b[36mYou (typed):\x1b[0m ${txt}`);
  sendWs({ realtimeInput: { text: txt } });
});

function shutdown() {
  if (shuttingDown) return;
  shuttingDown = true;
  if (visionTimer) clearInterval(visionTimer);
  console.log("\x1b[90mShutting down PC Pilot v1.1...\x1b[0m");
  try { ws?.close(); } catch {}
  try { sendHost({ op: "quit" }); } catch {}
  setTimeout(() => process.exit(0), 250);
}

process.on("SIGINT", shutdown);
host.on("exit", () => {
  if (!shuttingDown) {
    shuttingDown = true;
    if (visionTimer) clearInterval(visionTimer);
    process.exit(0);
  }
});
