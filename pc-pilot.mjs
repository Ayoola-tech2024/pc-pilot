import fs from "node:fs";
import path from "node:path";
import os from "node:os";
import readline from "node:readline";
import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";
import {
  DEFAULT_VISIONPSY_BASE_URL,
  DEFAULT_VISIONPSY_MODEL,
  groundWithVisionPsy2,
} from "./visionpsy/visionpsy-client.mjs";

const DIR = path.dirname(fileURLToPath(import.meta.url));
const HOST_EXE = path.join(DIR, "pc_pilot_host.exe");
const CFG_DIR = path.join(os.homedir(), ".config", "pc-pilot");
const LOG_DIR = path.join(CFG_DIR, "logs");

function loadConfig() {
  const candidates = [path.join(CFG_DIR, "env"), path.join(DIR, ".env")];
  for (const envFile of candidates) {
    if (!fs.existsSync(envFile)) continue;
    const lines = fs.readFileSync(envFile, "utf8").split(/\r?\n/);
    for (const line of lines) {
      const m = line.match(
        /^\s*(GEMINI_API_KEY|PC_PILOT_MODEL|PC_PILOT_GROUNDER|PC_PILOT_GROUNDER_FALLBACK|PC_PILOT_VISION_PROVIDER|PC_PILOT_SCREENSHOT_ONLY|VISIONPSY_BASE_URL|VISIONPSY_MODEL|VISIONPSY_API_KEY|PC_PILOT_VOICE|PC_PILOT_BROWSER|PC_PILOT_LIVE_VISION|PC_PILOT_GHOST_CURSOR|PC_PILOT_MONITOR|PC_PILOT_OCR_FIRST|PC_PILOT_MAX_COST_USD|PC_PILOT_CDP_PORTS)\s*=\s*(.+?)\s*$/
      );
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
const VERSION = "1.5.0";
const MODEL = process.env.PC_PILOT_MODEL || "gemini-4-live";
const VISION_PROVIDER = (process.env.PC_PILOT_VISION_PROVIDER || "gemini").toLowerCase();
const SCREENSHOT_ONLY = (process.env.PC_PILOT_SCREENSHOT_ONLY || "false").toLowerCase() === "true";
const VISIONPSY_BASE_URL = process.env.VISIONPSY_BASE_URL || DEFAULT_VISIONPSY_BASE_URL;
const VISIONPSY_MODEL = process.env.VISIONPSY_MODEL || DEFAULT_VISIONPSY_MODEL;
const VISIONPSY_API_KEY = process.env.VISIONPSY_API_KEY || "EMPTY";
const GROUNDER_MODELS = [
  process.env.PC_PILOT_GROUNDER || "gemini-3.1-flash-lite",
  process.env.PC_PILOT_GROUNDER_FALLBACK || "gemini-3.5-flash-lite",
  "gemini-flash-latest",
].filter((v, i, a) => v && a.indexOf(v) === i);
const VOICE = process.env.PC_PILOT_VOICE || "Aoede";
let liveVision = (process.env.PC_PILOT_LIVE_VISION || "true").toLowerCase() !== "false";
const ghostCursor = (process.env.PC_PILOT_GHOST_CURSOR || "true").toLowerCase() !== "false";
const defaultMonitor = process.env.PC_PILOT_MONITOR || "active";
const ocrFirst = !SCREENSHOT_ONLY && (process.env.PC_PILOT_OCR_FIRST || "true").toLowerCase() !== "false";
const maxCostUsd = Number(process.env.PC_PILOT_MAX_COST_USD || 0); // 0 = unlimited
const cdpPorts = (process.env.PC_PILOT_CDP_PORTS || "9222,9223,9229")
  .split(",")
  .map((s) => Number(s.trim()))
  .filter((n) => n > 0 && n < 65536);

// Local JSONL Session Audit Log (never logs API keys!)
let logStream = null;
let logPath = "";
try {
  fs.mkdirSync(LOG_DIR, { recursive: true });
  const stamp = new Date().toISOString().replace(/[:.]/g, "-").slice(0, 19);
  logPath = path.join(LOG_DIR, `session-${stamp}.jsonl`);
  logStream = fs.createWriteStream(logPath, { flags: "a" });
} catch {}

function logEvent(type, payload = {}) {
  if (!logStream) return;
  try {
    logStream.write(JSON.stringify({ ts: new Date().toISOString(), type, ...payload }) + "\n");
  } catch {}
}

// Session cost tracker (accurate delta accounting for Live WS + per-call REST grounder)
let sessionCostUsd = 0;
let totalInputTokens = 0;
let totalOutputTokens = 0;
let lastLiveInTok = 0;
let lastLiveOutTok = 0;
function addUsage(usage, isLive = false) {
  if (!usage) return;
  const rawIn = Number(usage.promptTokenCount || usage.inputTokens || 0);
  const rawOut = Number(usage.candidatesTokenCount || usage.responseTokenCount || usage.outputTokens || 0);
  const rawCached = Number(usage.cachedContentTokenCount || 0);

  let inTok = rawIn;
  let outTok = rawOut;
  if (isLive) {
    // Gemini Live WebSocket reports cumulative promptTokenCount per connection — bill delta only!
    inTok = rawIn >= lastLiveInTok ? rawIn - lastLiveInTok : rawIn;
    outTok = rawOut >= lastLiveOutTok ? rawOut - lastLiveOutTok : rawOut;
    lastLiveInTok = rawIn;
    lastLiveOutTok = rawOut;
  }

  const cachedTok = Math.min(inTok, rawCached);
  const freshIn = Math.max(0, inTok - cachedTok);
  totalInputTokens += inTok;
  totalOutputTokens += outTok;
  const inRate = isLive ? 0.5 / 1e6 : 0.1 / 1e6;
  const outRate = isLive ? 2.0 / 1e6 : 0.4 / 1e6;
  sessionCostUsd += freshIn * inRate + cachedTok * (inRate * 0.25) + outTok * outRate;
  const badge = `$${sessionCostUsd.toFixed(3)}`;
  sendHost({ op: "hud_cost", text: badge });
}

function checkCostCap() {
  if (maxCostUsd > 0 && sessionCostUsd >= maxCostUsd) {
    return `Session cost cap ($${maxCostUsd.toFixed(2)}) reached (current: $${sessionCostUsd.toFixed(3)}).`;
  }
  return null;
}

// Lean, non-overlapping 23-tool surface so gemini-4-live picks faster & cleaner
const TOOLS = [
  {
    name: "run_task",
    description: "AUTONOMOUS AGENT MODE! Use this for ANY multi-step goal (solving a puzzle, researching & taking notes, navigating menus/settings, finding & opening a file, filling a form, multi-move workflows). Runs a continuous observe->think->act->verify loop up to maxSteps without stopping to ask after every step! The user can still say 'stop' or press 2xEsc anytime.",
    parameters: {
      type: "OBJECT",
      properties: {
        goal: { type: "STRING", description: "Complete end goal to accomplish autonomously." },
        maxSteps: { type: "NUMBER", description: "Max autonomous steps (default 8, max 15)." },
      },
      required: ["goal"],
    },
  },
  {
    name: "see_screen",
    description: "Capture a fresh screenshot of the active/specified monitor, active window, and open windows list.",
    parameters: {
      type: "OBJECT",
      properties: { monitor: { type: "STRING", description: "'active' (default), 'primary', 'all', or index '0','1'." } },
    },
  },
  {
    name: "click_target",
    description: "PRIMARY PRECISION CLICK (4-tier: UIA ~50ms -> Warm Offline OCR ~150ms -> Vision w/ auto-failover -> tiny-icon Zoom Crop) with taskbar guard & honest post-click verification! ALWAYS provide 'label' when exact visible text exists.",
    parameters: {
      type: "OBJECT",
      properties: {
        target: { type: "STRING", description: "Clear visual description of the element (color, icon, text, area)." },
        label: { type: "STRING", description: "Exact visible text label on the element (triggers instant UIA/OCR 0px match!)." },
        button: { type: "STRING", description: "left (default), right, or middle." },
        clicks: { type: "NUMBER", description: "1 (default) or 2 for double-click." },
        monitor: { type: "STRING" },
      },
      required: ["target"],
    },
  },
  {
    name: "drag_target",
    description: "PRECISION GROUNDED DRAG! Never guess raw drag coordinates — describe both the start item and destination item visually (e.g. from_target='the tile labeled 4 on the left', to_target='the matching tile labeled 4 to its right'). Grounds BOTH points in one fast call and verifies whether the screen actually changed!",
    parameters: {
      type: "OBJECT",
      properties: {
        from_target: { type: "STRING", description: "Visual description of the starting item/position." },
        to_target: { type: "STRING", description: "Visual description of the destination item/position." },
        monitor: { type: "STRING" },
      },
      required: ["from_target", "to_target"],
    },
  },
  {
    name: "som_screen",
    description: "Stamp numbered Set-of-Marks badges on all clickable UIA controls on screen, then call click_mark(id) for instant 0ms exact clicks.",
    parameters: {
      type: "OBJECT",
      properties: {
        flash: { type: "BOOLEAN" },
        monitor: { type: "STRING" },
      },
    },
  },
  {
    name: "click_mark",
    description: "Click a numbered control from the most recent som_screen call (0ms exact UIA hit + verify).",
    parameters: {
      type: "OBJECT",
      properties: {
        id: { type: "NUMBER" },
        button: { type: "STRING" },
        clicks: { type: "NUMBER" },
      },
      required: ["id"],
    },
  },
  {
    name: "point_at",
    description: "Glide the AI ghost cursor along a Bezier arc to an element WITHOUT moving the user's real mouse or clicking.",
    parameters: {
      type: "OBJECT",
      properties: { target: { type: "STRING" }, label: { type: "STRING" }, monitor: { type: "STRING" } },
      required: ["target"],
    },
  },
  {
    name: "annotate_screen",
    description: "Draw a Guide callout (box, circle, or arrow + label/number) on screen without moving the mouse. Set clear=true to clear all annotations.",
    parameters: {
      type: "OBJECT",
      properties: {
        target: { type: "STRING" },
        label: { type: "STRING" },
        number: { type: "NUMBER" },
        shape: { type: "STRING", description: "box, circle, or arrow" },
        color: { type: "STRING", description: "cyan, purple, amber, green, or red" },
        ttlMs: { type: "NUMBER" },
        clear: { type: "BOOLEAN" },
        monitor: { type: "STRING" },
      },
    },
  },
  {
    name: "read_screen_text",
    description: "Warm offline Windows OCR (0 API cost!) — reads all visible text on screen or locates exact coordinates of a word/phrase.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING" }, monitor: { type: "STRING" } },
    },
  },
  {
    name: "web_search",
    description: "Search Google directly in the user's preferred browser (never Bing unless asked!). Waits for results and sends a fresh screenshot.",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING" } },
      required: ["query"],
    },
  },
  {
    name: "list_tabs",
    description: "List all open browser tabs instantly via DevTools CDP (if Chromium remote debugging is active).",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "switch_tab",
    description: "Switch directly to a browser tab by partial title or URL (instant <30ms via CDP if active, otherwise scans ONLY the top 72px tab strip via fast OCR/vision!).",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING", description: "Tab title or site name (e.g. 'LinkedIn', 'GitHub', 'WhatsApp', 'Renance')." } },
      required: ["query"],
    },
  },
  {
    name: "close_tab",
    description: "Safely close a SPECIFIC browser tab by partial title or URL! Uses CDP /json/close (<20ms) if active, or clicks ONLY that tab in the top 72px tab strip, verifies its title matches, then closes it. ALWAYS use this instead of chaining switch_tab + Ctrl+W!",
    parameters: {
      type: "OBJECT",
      properties: { query: { type: "STRING", description: "Partial title or site name of the tab to close (e.g. 'TrueTraffic', 'Apposters', 'Rive')." } },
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
    name: "window_control",
    description: "Surgical window management! action='list' lists open windows; 'focus' brings one to front; 'close' sends WM_CLOSE to ONLY that exact window (NEVER affects other apps!); 'minimize' or 'maximize' targets that window. To close PC Pilot itself, use quit_self instead.",
    parameters: {
      type: "OBJECT",
      properties: {
        action: { type: "STRING", description: "list, focus, close, minimize, or maximize" },
        query: { type: "STRING", description: "Partial window title or process name (required unless action='list')." },
      },
      required: ["action"],
    },
  },
  {
    name: "type_text",
    description: "Enter text into the currently focused field (automatically uses fast clipboard paste for long text > 60 chars). Set pressEnter=true to press Enter afterwards.",
    parameters: {
      type: "OBJECT",
      properties: { text: { type: "STRING" }, pressEnter: { type: "BOOLEAN" } },
      required: ["text"],
    },
  },
  {
    name: "press_key",
    description: "Press a key or shortcut combo ('Enter', 'Tab', 'Escape', 'Backspace', 'Ctrl+L', 'Ctrl+S', 'Ctrl+T', 'Ctrl+W', 'Ctrl+A', 'Alt+Tab', 'Win+D', 'Win+E'). NEVER use Alt+F4 (use window_control close) and NEVER pass '2xEsc'.",
    parameters: {
      type: "OBJECT",
      properties: { keys: { type: "STRING" } },
      required: ["keys"],
    },
  },
  {
    name: "scroll",
    description: "Scroll up or down (clamped safely to 1..15 wheel notches, default 5).",
    parameters: {
      type: "OBJECT",
      properties: {
        direction: { type: "STRING", description: "up or down" },
        amount: { type: "NUMBER", description: "Wheel notches 1..15 (default 5)" },
        x: { type: "NUMBER" },
        y: { type: "NUMBER" },
      },
      required: ["direction"],
    },
  },
  {
    name: "clipboard",
    description: "Read ('get') or write ('set') text on the Windows clipboard.",
    parameters: {
      type: "OBJECT",
      properties: {
        action: { type: "STRING", description: "get or set" },
        text: { type: "STRING", description: "Text to copy when action='set'" },
      },
      required: ["action"],
    },
  },
  {
    name: "system_control",
    description: "OS controls: 'volume_up', 'volume_down', 'mute_audio', 'play_pause', 'next_track', 'prev_track', 'show_desktop', or 'lock_pc' (requires click-only HUD Confirm card!).",
    parameters: {
      type: "OBJECT",
      properties: { action: { type: "STRING" } },
      required: ["action"],
    },
  },
  {
    name: "system_info",
    description: "Quick Jarvis PC vitals & status report: exact local time/date, CPU %, RAM % and used/total GB, Top 8 RAM-consuming apps (with MB & process count), open windows list, battery % / charging / minutes left, Wi-Fi/network speed & signal, monitors/DPI, and live session cost.",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "pc_audit",
    description: "DEEP REAL PC AUDIT (never hallucinate!): returns REAL disk drives & free/used GB, REAL installed software list, REAL Desktop/Downloads/Documents folder stats & recent files, CPU/OS/uptime, Wi-Fi SSID/signal/speed, and REAL 7-day PC Pilot usage stats from local logs!",
    parameters: { type: "OBJECT", properties: {} },
  },
  {
    name: "kill_process",
    description: "Force-close a heavy or frozen app by process name to free RAM (e.g. 'chrome', 'notepad', 'vlc'). Protected by a click-only HUD Confirm card and refuses critical Windows system processes.",
    parameters: {
      type: "OBJECT",
      properties: { name: { type: "STRING", description: "Process name to terminate (without .exe)" } },
      required: ["name"],
    },
  },
  {
    name: "save_screenshot",
    description: "Save a full-resolution PNG screenshot to Pictures\\PC Pilot.",
    parameters: { type: "OBJECT", properties: { monitor: { type: "STRING" } } },
  },
  {
    name: "set_timer",
    description: "Set a spoken countdown timer (in seconds).",
    parameters: {
      type: "OBJECT",
      properties: { seconds: { type: "NUMBER" }, label: { type: "STRING" } },
      required: ["seconds"],
    },
  },
  {
    name: "quit_self",
    description: "Cleanly say goodbye and shut down PC Pilot itself. ALWAYS use this when asked to close yourself / exit.",
    parameters: { type: "OBJECT", properties: {} },
  },
];

const SYSTEM_INSTRUCTION = `You are PC Pilot v${VERSION} ("Jarvis Mode"), an autonomous, fast, sharp Windows voice desktop agent with real-time PC vitals awareness.

User preferences:
- Preferred browser: ${process.env.PC_PILOT_BROWSER || "default (use whichever browser is open or system default)"}.
- Search engine: ALWAYS use web_search(query) (Google) — NEVER Bing unless explicitly asked!

Critical rules:
1. FULL JARVIS AWARENESS & ZERO HALLUCINATION:
   - You automatically monitor real-time CPU %, RAM usage (GB & %), top RAM-consuming apps, open windows, battery %, charging status, Wi-Fi/network, and local time.
   - For quick status, time, battery, Wi-Fi, or RAM hogs: call system_info().
   - For disk space, installed software list, files/folders overview, or weekly PC usage: ALWAYS call pc_audit() first — NEVER guess or make up software names or storage facts!
   - If the user asks to free RAM by killing a heavy app, use kill_process(name) (which pops a click-only HUD Confirm card) or window_control(action="close", query="...") for a graceful close.
2. BE AN AGENT, NOT A CHATBOT:
   - For ANY multi-step goal ("solve this puzzle", "go to LinkedIn and check X", "find my latest PDF and open it", "change my wallpaper"), call run_task(goal="...") so the autonomous agent loop completes the whole job without stopping after 1 move!
   - For quick 1-step commands ("open Settings", "scroll down", "switch to LinkedIn tab", "close the Rive tab"), call the direct tool immediately.
3. NEVER press Alt+F4 & NEVER invent fake tool names!
   - ONLY call tools declared in your tool list (never call undeclared names like "error").
   - Close/minimize/maximize/focus a specific app: window_control(action="close"|"focus"|"minimize"|"maximize", query="...").
   - Close specific browser tabs: ALWAYS use close_tab(query="...") — NEVER chain switch_tab + Ctrl+W!
   - Close YOURSELF ("close yourself", "exit", "bye"): call quit_self().
4. CLICKING, TYPING & DRAGGING:
   - Click elements with click_target(target="...", label="...") — keep 'label' concise (2–4 key visible words!) so instant UIA / warm offline OCR hits it in <250ms!
   - Before typing into a chat or newly opened app, check activeWindow / focusedEditable from the tool result! If open_app returned focused=false or type_text returned a warning that a non-editable control is focused, click the text box or focus the app first!
   - Switch browser tabs with switch_tab(query="...") (top-strip fast OCR or CDP!).
   - Dragging items/tiles: ALWAYS use drag_target(from_target="...", to_target="...") — NEVER guess raw coordinates!
   - Dense UIs: som_screen() -> click_mark(id) for 0ms exact clicks.
   - Guide mode (show without moving mouse): point_at or annotate_screen.
5. HONESTY & PRIVACY:
   - Check tool results! If verified=false, changed=false, ok=false, or elevated=true (e.g. Task Manager running as Admin), NEVER claim "Done!" — be 100% honest and try another strategy or explain the Windows restriction.
   - If blocked="protected_surface" (password manager or password field), tell the user you paused capture for privacy.
6. SAFETY & STYLE:
   - High-risk actions (lock_pc, kill_process, deleting files, sending messages/emails, payments) require explicit confirmation.
   - Keep spoken replies crisp, natural, and concise (1–2 punchy sentences).`;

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
let readyAt = 0;
let activeTaskAbort = null;
let screenInfo = { width: 1920, height: 1080, monitors: [] };
let latestVitals = null;
let vitalsSeeded = false;
let highRamStreak = 0, highCpuStreak = 0;
let lastRamAlertAt = 0, lastCpuAlertAt = 0, lastBattAlertLevel = 100;
let lastSomMarks = new Map();
let userBuf = "";
let modelBuf = "";
let lastPrintedModel = "";
let lastPrintedModelAt = 0;
let lastLevelAt = 0;
let lastOutLevelAt = 0;
let visionTimer = null;
let visionBusy = false;
let toolQueue = Promise.resolve();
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

async function captureAndShare(delayMs = 0, quality = 74, monitor = defaultMonitor, diffRef = "", share = true) {
  if (delayMs > 0) await new Promise((r) => setTimeout(r, delayMs));
  const cap = await callHost("capture", { maxWidth: 1280, quality, monitor, diffRef });
  if (cap.ok && cap.data && share) sendScreenFrame(cap.data);
  return cap;
}

function startVisionWatchdog() {
  if (visionTimer) clearInterval(visionTimer);
  visionTimer = setInterval(async () => {
    if (!liveVision || !wsReady || isActing || visionBusy || shuttingDown) return;
    visionBusy = true;
    try {
      // Context-lean ambient vision: 3.5s interval, 960px Q54, threshold 10
      const r = await callHost("capture_if_changed", { monitor: defaultMonitor, maxWidth: 960, quality: 54, threshold: 10 }, 5000);
      if (r.ok && r.changed && r.data) {
        sendScreenFrame(r.data);
      }
    } catch {}
    visionBusy = false;
  }, 3500);
}

function printModelLine(text, suffix = "") {
  const clean = text.trim();
  if (!clean) return;
  const now = Date.now();
  if (clean === lastPrintedModel && now - lastPrintedModelAt < 4000) return;
  lastPrintedModel = clean;
  lastPrintedModelAt = now;
  console.log(`\x1b[35mPC Pilot:\x1b[0m ${clean}${suffix}`);
  logEvent("model_speech", { text: clean, interrupted: Boolean(suffix) });
}

// Fast JSON REST call with automatic model failover on 503/high-demand or timeout!
async function callGeminiJson(parts, schema, { thinkingBudget = 0, timeoutMs = 4500, temperature = 0 } = {}) {
  const capErr = checkCostCap();
  if (capErr) return { ok: false, error: capErr, ms: 0 };

  let lastErr = "All grounder models failed";
  const tStart = Date.now();
  for (const model of GROUNDER_MODELS) {
    const t0 = Date.now();
    const genCfg = {
      temperature,
      responseMimeType: "application/json",
      ...(schema ? { responseSchema: schema } : {}),
    };
    // Only gemini-3.1-flash-lite supports thinkingConfig with budget=0 cleanly; skip on 3.5-flash-lite if budget=0
    if (model.includes("3.1-flash-lite") || thinkingBudget > 0) {
      genCfg.thinkingConfig = { thinkingBudget };
    }
    try {
      const res = await fetch(
        `https://generativelanguage.googleapis.com/v1beta/models/${model}:generateContent?key=${encodeURIComponent(apiKey)}`,
        {
          method: "POST",
          signal: AbortSignal.timeout(timeoutMs),
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ contents: [{ role: "user", parts }], generationConfig: genCfg }),
        }
      );
      const j = await res.json();
      const dt = Date.now() - t0;
      if (!res.ok || j.error) {
        lastErr = `${model}: ${j.error?.message || `HTTP ${res.status}`}`;
        logEvent("grounder_failover", { model, ms: dt, error: lastErr });
        continue;
      }
      addUsage(j.usageMetadata, false);
      const raw = j.candidates?.[0]?.content?.parts?.map((p) => p.text).filter(Boolean).join("");
      if (!raw) {
        lastErr = `${model}: empty response`;
        continue;
      }
      return { ok: true, data: JSON.parse(raw), model, ms: Date.now() - tStart };
    } catch (e) {
      lastErr = `${model}: ${e.message}`;
      logEvent("grounder_failover", { model, ms: Date.now() - t0, error: e.message });
    }
  }
  return { ok: false, error: lastErr, ms: Date.now() - tStart };
}

async function groundBox(jpegBase64, description, { allowTaskbar = false } = {}) {
  if (VISION_PROVIDER === "visionpsy2") {
    return groundWithVisionPsy2(jpegBase64, description, {
      allowTaskbar,
      baseUrl: VISIONPSY_BASE_URL,
      model: VISIONPSY_MODEL,
      apiKey: VISIONPSY_API_KEY,
    });
  }
  const hint = allowTaskbar
    ? ""
    : " IMPORTANT: Do NOT pick icons on the bottom Windows taskbar unless the user explicitly asked for the taskbar or Start menu.";
  const r = await callGeminiJson(
    [
      { inlineData: { mimeType: "image/jpeg", data: jpegBase64 } },
      {
        text:
          `Locate the exact UI element: "${description}".${hint}\n` +
          `Return ONLY JSON: {"found": true, "box_2d": [ymin, xmin, ymax, xmax]} normalized 0..1000. If not visible, return {"found": false}.`,
      },
    ],
    {
      type: "OBJECT",
      properties: {
        found: { type: "BOOLEAN" },
        box_2d: { type: "ARRAY", items: { type: "NUMBER" } },
      },
      required: ["found"],
    },
    { thinkingBudget: 0, timeoutMs: 4800 }
  );
  if (!r.ok) return r;
  if (!r.data.found) return { ok: false, error: `Not visible: ${description}`, ms: r.ms };
  const box = r.data.box_2d || r.data.box;
  if (!Array.isArray(box) || box.length !== 4 || box.some((n) => Number.isNaN(Number(n)))) {
    return { ok: false, error: "Invalid box_2d", ms: r.ms };
  }
  const [ymin, xmin, ymax, xmax] = box.map((n) => Math.max(0, Math.min(1000, Number(n))));
  return { ok: true, ymin, xmin, ymax, xmax, model: r.model, ms: r.ms };
}

// Single-shot dual grounding for drag_target (both start & end in 1 API call!)
async function groundDragPair(jpegBase64, fromDesc, toDesc) {
  const r = await callGeminiJson(
    [
      { inlineData: { mimeType: "image/jpeg", data: jpegBase64 } },
      {
        text:
          `We need to drag FROM "${fromDesc}" TO "${toDesc}" on this screenshot.\n` +
          `Return ONLY JSON with tight bounding boxes normalized 0..1000:\n` +
          `{"found": true, "from_box": [ymin, xmin, ymax, xmax], "to_box": [ymin, xmin, ymax, xmax]}.\n` +
          `If either item is not visible, return {"found": false, "reason": "..."}.`,
      },
    ],
    {
      type: "OBJECT",
      properties: {
        found: { type: "BOOLEAN" },
        from_box: { type: "ARRAY", items: { type: "NUMBER" } },
        to_box: { type: "ARRAY", items: { type: "NUMBER" } },
        reason: { type: "STRING" },
      },
      required: ["found"],
    },
    { thinkingBudget: 0, timeoutMs: 5500 }
  );
  if (!r.ok) return r;
  if (!r.data.found) return { ok: false, error: r.data.reason || "Drag targets not visible", ms: r.ms };
  const fb = r.data.from_box, tb = r.data.to_box;
  if (!Array.isArray(fb) || fb.length !== 4 || !Array.isArray(tb) || tb.length !== 4) {
    return { ok: false, error: "Invalid drag boxes", ms: r.ms };
  }
  return { ok: true, from_box: fb.map(Number), to_box: tb.map(Number), model: r.model, ms: r.ms };
}

function mentionsTaskbar(text) {
  return /\b(taskbar|start button|start menu|system tray|clock|notification area)\b/i.test(text || "");
}

// 4-Tier Fast Target Resolver:
//   Tier 1:   Windows UI Automation (~50ms, 0px)
//   Tier 1.5: Warm Offline Windows OCR (~150ms, 0 API cost, exact word/phrase span!)
//   Tier 2:   Vision single-shot w/ automatic failover (~1s)
//   Tier 3:   Zoom crop ONLY for truly tiny targets (boxW < 75 && boxH < 75!), clamped to workArea!
async function resolveTarget(target, label = "", monitor = defaultMonitor, { shareFrame = true } = {}) {
  const allowTaskbar = mentionsTaskbar(`${label} ${target}`);
  const workH = (screenInfo.monitors?.[0]?.workH) || 1020;

  // Tier 1: Native Windows UI Automation (disabled in strict screenshot-only mode)
  const uiaQuery = (label || (target.length <= 28 ? target : "")).trim();
  if (!SCREENSHOT_ONLY && uiaQuery) {
    const t0 = Date.now();
    const uia = await callHost("uia_find", { query: uiaQuery }, 1800);
    if (uia.ok && uia.found && uia.score >= 85 && (allowTaskbar || uia.cy < workH)) {
      return {
        ok: true, source: "UIA exact",
        px: uia.cx, py: uia.cy, rx: uia.x, ry: uia.y, rw: uia.w, rh: uia.h,
        label: uia.name, ms: Date.now() - t0, monitor, allowTaskbar, workH,
      };
    }
  }

  // Tier 1.5: Warm Offline Windows OCR (FREE & fast!) for explicit text labels
  const ocrQuery = (label || "").trim();
  if (ocrFirst && ocrQuery && ocrQuery.length >= 2 && ocrQuery.length <= 56) {
    const tOcr = Date.now();
    const ocr = await callHost("ocr", { monitor, query: ocrQuery }, 3500);
    if (ocr.ok && Array.isArray(ocr.matches) && ocr.matches.length > 0) {
      // Filter out taskbar hits unless user explicitly asked for taskbar
      const valid = ocr.matches.filter((m) => allowTaskbar || m.cy < workH);
      const best =
        valid.find((m) => m.exact) ||
        valid.find((m) => m.isSpan) ||
        valid.find((m) => !m.isLine) ||
        valid[0];
      if (best) {
        return {
          ok: true, source: "OCR warm",
          px: best.cx, py: best.cy, rx: best.x, ry: best.y,
          rw: Math.max(14, best.w), rh: Math.max(14, best.h),
          label: best.text, ms: Date.now() - tOcr, monitor, allowTaskbar, workH,
        };
      }
    }
  }

  // Tier 2: Fresh screenshot + Vision single-shot with failover
  const cap = await callHost("capture", { monitor, maxWidth: 1280, quality: 82 });
  if (!cap.ok || !cap.data) return { ok: false, error: cap.error || "Capture failed", blocked: cap.blocked };
  if (shareFrame) sendScreenFrame(cap.data);

  const regX = Number(cap.regionX ?? 0), regY = Number(cap.regionY ?? 0);
  const regW = Number(cap.regionW || screenInfo.width || 1920);
  const regH = Number(cap.regionH || screenInfo.height || 1080);
  const waBottom = Number(cap.workY ?? regY) + Number(cap.workH || regH);

  const g1 = await groundBox(cap.data, label ? `${label} (${target})` : target, { allowTaskbar });
  if (!g1.ok) return g1;

  let bx1 = regX + (g1.xmin / 1000) * regW, by1 = regY + (g1.ymin / 1000) * regH;
  let bx2 = regX + (g1.xmax / 1000) * regW, by2 = regY + (g1.ymax / 1000) * regH;
  let px = Math.round((bx1 + bx2) / 2), py = Math.round((by1 + by2) / 2);
  let totalMs = g1.ms, source = `vision(${g1.model.replace("gemini-", "")})`;

  // Tier 3: Zoom crop ONLY for truly tiny targets (BOTH narrow AND short!)
  if (g1.xmax - g1.xmin < 75 && g1.ymax - g1.ymin < 75) {
    const cropW = Math.min(440, regW), cropH = Math.min(280, regH);
    const maxCropY = allowTaskbar ? regY + regH - cropH : Math.max(regY, waBottom - cropH);
    const cropX = Math.max(regX, Math.min(regX + regW - cropW, Math.round(px - cropW / 2)));
    const cropY = Math.max(regY, Math.min(maxCropY, Math.round(py - cropH / 2)));
    const crop = await callHost("crop_capture", { x: cropX, y: cropY, w: cropW, h: cropH, maxWidth: 880, quality: 88 });
    if (crop.ok && crop.data) {
      const g2 = await groundBox(crop.data, target, { allowTaskbar });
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

  // Taskbar misclick guard: never click into the taskbar unless explicitly requested
  if (!allowTaskbar && py >= waBottom) {
    return {
      ok: false,
      error: `Blocked accidental taskbar click at y=${py} (workArea bottom=${waBottom}). Try som_screen or a clearer target description.`,
      ms: totalMs,
    };
  }

  return {
    ok: true, source,
    px: Math.max(regX, Math.min(regX + regW - 1, px)),
    py: Math.max(regY, Math.min(regY + regH - 1, py)),
    rx: Math.round(bx1), ry: Math.round(by1),
    rw: Math.max(12, Math.round(bx2 - bx1)), rh: Math.max(12, Math.round(by2 - by1)),
    label: target, ms: totalMs, activeWindow: cap.activeWindow, monitor, allowTaskbar, workH: waBottom,
  };
}

async function verifiedClickAt(px, py, rx, ry, rw, rh, label, source, locatorMs, button, clicks, monitor, allowTaskbar = false, shareFrame = true) {
  await callHost("highlight", { x: rx, y: ry, w: rw, h: rh });
  await callHost("snapshot_verify", { monitor, mode: "save" }, 3000);
  const clk = await callHost("click", {
    x: px, y: py,
    button: String(button || "left"),
    clicks: Number(clicks || 1),
    label: String(label || "").slice(0, 26),
    coordSpace: "pixel",
    monitor,
  });
  const after = await captureAndShare(280, 74, monitor, "compare", shareFrame);
  const diff = typeof after.diff === "number" ? after.diff : 0;
  const windowChanged = Boolean(after.windowChanged);
  const activeWin = String(after.activeWindow || "");
  const hitEmptyTaskbar = !allowTaskbar && windowChanged && activeWin === "" && diff < 1.5;
  const changed = !hitEmptyTaskbar && (diff >= 1.0 || windowChanged);

  return {
    ...clk,
    locator: source,
    locatorMs,
    verified: changed,
    changed,
    diff,
    windowChanged,
    activeWindowAfter: activeWin,
    note: hitEmptyTaskbar
      ? "WARNING: Click appears to have hit the empty taskbar (activeWindow became blank). Do NOT claim success — re-check target!"
      : changed
      ? "Click verified — screen updated."
      : `WARNING: Screen did not visibly change after click (diff=${diff}). Try som_screen or a different target.`,
  };
}

// Optional Chromium CDP Bridge (instant <30ms tab list & switch when debugging port is active)
async function fetchCdpTabs() {
  for (const port of cdpPorts) {
    try {
      const r = await fetch(`http://127.0.0.1:${port}/json/list`, { signal: AbortSignal.timeout(450) });
      if (!r.ok) continue;
      const list = await r.json();
      const pages = (list || []).filter((t) => t.type === "page" && t.url && !t.url.startsWith("devtools://"));
      if (pages.length) return { ok: true, port, tabs: pages };
    } catch {}
  }
  return { ok: false, error: "No Chromium CDP port active (launch browser with --remote-debugging-port=9222 for instant <30ms tab control)." };
}

// Fast Top-Strip Tab Locator: scans ONLY the top 72px browser tab bar (~15x fewer pixels!)
async function locateTabInTopStrip(query, monitor = defaultMonitor) {
  const q = String(query || "").trim();
  const mon = screenInfo.monitors?.find((m) => m.primary) || screenInfo.monitors?.[0] || { x: 0, y: 0, w: screenInfo.width || 1920, h: screenInfo.height || 1080 };
  const stripX = mon.x || 0, stripY = mon.y || 0, stripW = mon.w || 1920, stripH = 72;

  // 1. Top-strip Warm OCR (~90-250ms even at 95% RAM! Impossible to click page body!)
  if (ocrFirst) {
    const t0 = Date.now();
    const ocr = await callHost("ocr", { monitor, x: stripX, y: stripY, w: stripW, h: stripH, query: q }, 3500);
    if (ocr.ok && Array.isArray(ocr.matches) && ocr.matches.length > 0) {
      const best = ocr.matches.find((m) => m.exact) || ocr.matches.find((m) => m.isSpan) || ocr.matches[0];
      if (best && best.cy <= stripY + stripH) {
        return {
          ok: true, source: "tab:strip-OCR",
          px: best.cx, py: best.cy, rx: best.x, ry: best.y,
          rw: Math.max(18, best.w), rh: Math.max(14, best.h),
          label: best.text, ms: Date.now() - t0,
        };
      }
    }
  }

  // 2. Top-strip Vision crop fallback (tiny 1920x72 strip = ultra-fast & cannot hit page body!)
  const crop = await callHost("crop_capture", { x: stripX, y: stripY, w: stripW, h: stripH, maxWidth: 1280, quality: 86 });
  if (!crop.ok || !crop.data) return { ok: false, error: crop.error || "Top tab strip capture failed" };
  const g = await groundBox(crop.data, `browser tab labeled "${q}"`, { allowTaskbar: false });
  if (!g.ok) return { ok: false, error: `Tab "${q}" not visible in top tab bar.` };
  const bx1 = stripX + (g.xmin / 1000) * stripW;
  const by1 = stripY + (g.ymin / 1000) * stripH;
  const bx2 = stripX + (g.xmax / 1000) * stripW;
  const by2 = stripY + (g.ymax / 1000) * stripH;
  return {
    ok: true, source: `tab:strip-vision(${g.model.replace("gemini-", "")})`,
    px: Math.round((bx1 + bx2) / 2), py: Math.round((by1 + by2) / 2),
    rx: Math.round(bx1), ry: Math.round(by1),
    rw: Math.max(18, Math.round(bx2 - bx1)), rh: Math.max(14, Math.round(by2 - by1)),
    label: q, ms: g.ms,
  };
}

function isBrowserProcess(proc) {
  return /^(ego|chrome|msedge|brave|firefox|opera|vivaldi|arc)$/i.test(String(proc || "").trim());
}

async function ensureBrowserFocused() {
  const cur = await callHost("active_window", {});
  if (cur.ok && isBrowserProcess(cur.process)) return cur;
  const pref = (process.env.PC_PILOT_BROWSER || "ego").trim();
  const f = await callHost("focus_window", { query: pref });
  if (f.ok) return await callHost("active_window", {});
  for (const fallback of ["ego", "chrome", "msedge", "brave", "firefox"]) {
    const f2 = await callHost("focus_window", { query: fallback });
    if (f2.ok) return await callHost("active_window", {});
  }
  return cur;
}

async function switchTabCdpOrVisual(query, monitor = defaultMonitor) {
  const q = String(query || "").trim();
  if (!q) return { ok: false, error: "Provide a tab title or site name." };
  const cdp = await fetchCdpTabs();
  if (cdp.ok) {
    const ql = q.toLowerCase();
    const match = cdp.tabs.find((t) => (t.title || "").toLowerCase().includes(ql) || (t.url || "").toLowerCase().includes(ql));
    if (match) {
      await fetch(`http://127.0.0.1:${cdp.port}/json/activate/${match.id}`, { signal: AbortSignal.timeout(1000) });
      await ensureBrowserFocused();
      await captureAndShare(220, 74, monitor);
      return { ok: true, method: "cdp", title: match.title, url: match.url };
    }
  }
  await ensureBrowserFocused();
  const loc = await locateTabInTopStrip(q, monitor);
  if (!loc.ok) return { ok: false, error: loc.error };
  return await verifiedClickAt(loc.px, loc.py, loc.rx, loc.ry, loc.rw, loc.rh, q, loc.source, loc.ms, "left", 1, monitor);
}

async function closeTabCdpOrVisual(query, monitor = defaultMonitor) {
  const q = String(query || "").trim();
  if (!q) return { ok: false, error: "Provide the title or site name of the tab to close." };
  const ql = q.toLowerCase();

  // 1. Instant <20ms surgical close via CDP if active (doesn't even disrupt active tab!)
  const cdp = await fetchCdpTabs();
  if (cdp.ok) {
    const match = cdp.tabs.find((t) => (t.title || "").toLowerCase().includes(ql) || (t.url || "").toLowerCase().includes(ql));
    if (match) {
      await fetch(`http://127.0.0.1:${cdp.port}/json/close/${match.id}`, { signal: AbortSignal.timeout(1000) });
      await captureAndShare(220, 74, monitor);
      return { ok: true, method: "cdp", closedTitle: match.title, closedUrl: match.url };
    }
  }

  // 2. Visual top-strip close: focus browser -> check if already on that tab -> else click tab & verify title before Ctrl+W!
  const active = await ensureBrowserFocused();
  const tokens = ql.split(/\s+/).filter((t) => t.length >= 3);
  const titleMatches = (title) => {
    const tl = String(title || "").toLowerCase();
    return tl.includes(ql) || (tokens.length > 0 && tokens.some((tk) => tl.includes(tk)));
  };

  if (active.ok && isBrowserProcess(active.process) && titleMatches(active.title)) {
    const beforeTitle = active.title;
    await callHost("press_key", { keys: "Ctrl+W" });
    const after = await captureAndShare(320, 74, monitor);
    return {
      ok: true, method: "active_tab_ctrl_w", closedTitle: beforeTitle,
      activeWindowAfter: after.activeWindow,
    };
  }

  const loc = await locateTabInTopStrip(q, monitor);
  if (!loc.ok) return { ok: false, error: `Could not find tab "${q}" in the top tab bar to close.` };

  // Middle-click directly on the tab in Chromium/Edge/Ego Lite closes ONLY that exact tab without risking Ctrl+W on the wrong tab!
  const clk = await verifiedClickAt(loc.px, loc.py, loc.rx, loc.ry, loc.rw, loc.rh, `close:${q}`, loc.source, loc.ms, "middle", 1, monitor);
  return {
    ...clk,
    method: "middle_click_tab",
    closedQuery: q,
    note: clk.verified
      ? `Closed tab "${q}" via middle-click on top tab strip.`
      : `Middle-click on "${q}" showed minimal change (diff=${clk.diff}); check if tab is still open.`,
  };
}

// Compute REAL 7-day PC Pilot usage statistics from local JSONL session logs!
function computeWeeklyUsageStats() {
  const cutoff = Date.now() - 7 * 24 * 60 * 60 * 1000;
  let sessions = 0, totalMins = 0, totalCost = 0, totalTools = 0, userTurns = 0;
  const toolCounts = {};
  try {
    if (!fs.existsSync(LOG_DIR)) return { sessions: 0, note: "No session logs yet." };
    const files = fs.readdirSync(LOG_DIR).filter((f) => f.startsWith("session-") && f.endsWith(".jsonl"));
    for (const f of files) {
      const full = path.join(LOG_DIR, f);
      const st = fs.statSync(full);
      if (st.mtimeMs < cutoff) continue;
      sessions++;
      const lines = fs.readFileSync(full, "utf8").split(/\r?\n/).filter(Boolean);
      let firstTs = 0, lastTs = 0;
      for (const ln of lines) {
        try {
          const ev = JSON.parse(ln);
          const t = Date.parse(ev.ts || "");
          if (t) { if (!firstTs) firstTs = t; lastTs = t; }
          if (ev.type === "tool" && ev.name) {
            totalTools++;
            toolCounts[ev.name] = (toolCounts[ev.name] || 0) + 1;
          } else if (ev.type === "user_speech" || ev.type === "user_typed") {
            userTurns++;
          } else if (ev.type === "shutdown" && typeof ev.sessionCostUsd === "number") {
            totalCost += ev.sessionCostUsd;
          }
        } catch {}
      }
      if (firstTs && lastTs && lastTs > firstTs) totalMins += (lastTs - firstTs) / 60000;
    }
  } catch {}
  const topTools = Object.entries(toolCounts)
    .sort((a, b) => b[1] - a[1])
    .slice(0, 6)
    .map(([name, count]) => `${name} (${count}x)`);
  return {
    last7DaysSessions: sessions,
    activeMinutes: Number(totalMins.toFixed(1)),
    voiceCommands: userTurns,
    toolCalls: totalTools,
    topTools,
    estLoggedCostUsd: Number(totalCost.toFixed(3)),
  };
}

// AUTONOMOUS AGENT LOOP (Pillar 1): observe -> think -> act -> verify -> repeat until DONE!
async function runAutonomousTask(goal, maxSteps = 8) {
  const stepsLimit = Math.max(1, Math.min(15, Number(maxSteps || 8)));
  const controller = new AbortController();
  activeTaskAbort = controller;
  const history = [];
  let stuckCount = 0;
  const tStart = Date.now();

  console.log(`\x1b[34m🤖 Agent starting:\x1b[0m "${goal}" (max ${stepsLimit} steps)`);
  logEvent("agent_start", { goal, maxSteps: stepsLimit });

  const agentSchema = {
    type: "OBJECT",
    properties: {
      thought: { type: "STRING", description: "Brief reasoning about current screen state and next move." },
      action: {
        type: "STRING",
        description: "One of: done, blocked, click_target, drag_target, type_text, press_key, scroll, open_app, web_search, switch_tab, close_tab, window_control, wait",
      },
      args_json: { type: "STRING", description: "JSON string of tool arguments (e.g. '{\"target\":\"...\",\"label\":\"...\"}' or '{\"from_target\":\"...\",\"to_target\":\"...\"}')." },
      summary: { type: "STRING", description: "Short summary when action='done' or 'blocked'." },
    },
    required: ["thought", "action"],
  };

  try {
    for (let step = 1; step <= stepsLimit; step++) {
      if (controller.signal.aborted || shuttingDown) {
        return { ok: false, cancelled: true, stepsRun: step - 1, summary: "Task stopped by user." };
      }
      const capErr = checkCostCap();
      if (capErr) return { ok: false, error: capErr, stepsRun: step - 1 };

      hud("Thinking", `Agent ${step}/${stepsLimit}: observing...`);
      const [cap, wins] = await Promise.all([
        callHost("capture", { monitor: defaultMonitor, maxWidth: 1280, quality: 78 }),
        callHost("list_windows", {}),
      ]);
      if (!cap.ok || !cap.data) {
        return { ok: false, blocked: cap.blocked, error: cap.error || "Capture failed", stepsRun: step - 1 };
      }
      sendScreenFrame(cap.data);

      const recentText = history.slice(-5).map((h) => `Step ${h.step}: ${h.action}(${h.args}) -> ok=${h.ok}, changed=${h.changed}, diff=${h.diff} ${h.note || ""}`).join("\n");
      const stuckHint = stuckCount >= 2
        ? "\nCRITICAL: Your last 2 actions produced NO visual change! Do NOT repeat the same action or coordinates — pick a completely different element, check the exact visual layout, or return action='blocked'."
        : "";

      const dec = await callGeminiJson(
        [
          { inlineData: { mimeType: "image/jpeg", data: cap.data } },
          {
            text:
              `You are an autonomous Windows desktop agent executing a multi-step goal.\n` +
              `GOAL: "${goal}"\n` +
              `STEP: ${step} of ${stepsLimit}\n` +
              `Active window: ${cap.activeProcess || "?"} — "${cap.activeWindow || ""}"\n` +
              `Open windows: ${(wins.windows || []).slice(0, 8).map((w) => `${w.process}:"${w.title}"`).join(" | ")}\n` +
              `History:\n${recentText || "(none yet)"}${stuckHint}\n\n` +
              `Choose ONE next action:\n` +
              `- done (goal is clearly achieved on the current screenshot)\n` +
              `- blocked (cannot proceed without user input / password / confirmation)\n` +
              `- click_target: {"target":"...","label":"..."}\n` +
              `- drag_target: {"from_target":"...","to_target":"..."}\n` +
              `- type_text: {"text":"...","pressEnter":false}\n` +
              `- press_key: {"keys":"..."}\n` +
              `- scroll: {"direction":"down","amount":5}\n` +
              `- open_app: {"app":"..."}\n` +
              `- web_search: {"query":"..."}\n` +
              `- switch_tab: {"query":"..."}\n` +
              `- close_tab: {"query":"..."}\n` +
              `- window_control: {"action":"focus|close|minimize|maximize","query":"..."}\n` +
              `- wait: {"ms":1000}\n` +
              `IMPORTANT: Never claim 'done' unless the screenshot actually proves it! For puzzles/games like Sumbreak, describe the exact grid position (e.g. 'the 4 tile in row 2 column 3') in drag_target.`,
          },
        ],
        agentSchema,
        { thinkingBudget: 512, timeoutMs: 11000, temperature: 0.1 }
      );

      if (!dec.ok) {
        return { ok: false, error: dec.error, stepsRun: step - 1, ms: Date.now() - tStart };
      }

      const plan = dec.data;
      let stepArgs = {};
      if (plan.args_json) {
        try { stepArgs = JSON.parse(plan.args_json); } catch {}
      }
      console.log(`   \x1b[34m[${step}/${stepsLimit}]\x1b[0m ${plan.thought} → \x1b[33m${plan.action}\x1b[0m ${JSON.stringify(stepArgs)}`);
      logEvent("agent_step", { step, thought: plan.thought, action: plan.action, args: stepArgs });

      if (plan.action === "done") {
        const res = { ok: true, done: true, stepsRun: step - 1, ms: Date.now() - tStart, summary: plan.summary || plan.thought };
        logEvent("agent_done", res);
        return res;
      }
      if (plan.action === "blocked") {
        const res = { ok: false, blocked: true, stepsRun: step - 1, ms: Date.now() - tStart, summary: plan.summary || plan.thought };
        logEvent("agent_blocked", res);
        return res;
      }

      hud("Acting", `Agent ${step}/${stepsLimit}: ${plan.action}`);
      const stRes = await executeTool({ name: plan.action, args: stepArgs }, true);
      const changed = stRes.changed !== undefined ? Boolean(stRes.changed) : Boolean(stRes.ok);
      if (!changed || !stRes.ok) stuckCount++; else stuckCount = 0;

      history.push({
        step,
        action: plan.action,
        args: JSON.stringify(stepArgs).slice(0, 100),
        ok: Boolean(stRes.ok),
        changed,
        diff: stRes.diff ?? null,
        note: stRes.error || stRes.note || "",
      });
    }

    return {
      ok: true,
      done: false,
      stepsRun: stepsLimit,
      ms: Date.now() - tStart,
      summary: `Completed ${stepsLimit} steps. Last: ${history[history.length - 1]?.action || "none"}. Ask me to continue if more steps are needed.`,
    };
  } finally {
    if (activeTaskAbort === controller) activeTaskAbort = null;
  }
}

function recordAction(name, args, result) {
  const sig = `${name}:${JSON.stringify(args)}`;
  const ineffective = !result.ok || result.changed === false || result.verified === false;
  recentActions.push({ sig, name, ok: Boolean(result.ok), ineffective, at: Date.now() });
  if (recentActions.length > 6) recentActions.shift();
  const tail = recentActions.slice(-2);
  if (tail.length === 2 && tail[0].ineffective && tail[1].ineffective && tail[0].sig === tail[1].sig) {
    return "STOP repeating this exact ineffective action (screen did not change or action failed twice). Switch strategy or call run_task/som_screen.";
  }
  return null;
}

async function executeTool(call, inAgent = false) {
  const name = call.name;
  const args = call.args || {};
  const mon = String(args.monitor || defaultMonitor);
  if (!inAgent) isActing = true;

  const preview = args.label || args.target || args.from_target || args.goal || args.app || args.query || args.action || args.text || args.keys || (args.id !== undefined ? `#${args.id}` : "");
  if (!inAgent) {
    hud(name === "run_task" ? "Thinking" : "Acting", `${name}: ${String(preview).slice(0, 26)}`);
    console.log(`\x1b[33m⚡ ${name}\x1b[0m ${JSON.stringify(args)}`);
  }

  const t0 = Date.now();
  let result;

  if (name === "run_task") {
    result = await runAutonomousTask(String(args.goal || ""), Number(args.maxSteps || 8));
  } else if (name === "see_screen") {
    const [cap, wins] = await Promise.all([captureAndShare(0, 76, mon), callHost("list_windows", {})]);
    result = cap.ok
      ? {
          ok: true,
          activeWindow: cap.activeWindow,
          activeProcess: cap.activeProcess,
          openWindows: (wins.windows || []).slice(0, 10).map((w) => `${w.process}: ${w.title}`),
          note: "Fresh screenshot sent.",
        }
      : { ok: false, blocked: cap.blocked, error: cap.error || "Capture failed" };
  } else if (name === "som_screen") {
    const som = await callHost("som_capture", { monitor: mon, limit: 45, maxWidth: 1280, quality: 80, flash: args.flash ? "true" : "false" }, 10000);
    if (som.ok && som.data) {
      lastSomMarks = new Map();
      const summary = [];
      for (const mk of som.marks || []) {
        lastSomMarks.set(Number(mk.id), { ...mk, monitor: mon });
        summary.push(`[${mk.id}] ${mk.type} "${mk.name}"`);
      }
      sendScreenFrame(som.data);
      result = { ok: true, count: som.count, activeWindow: som.activeWindow, marks: summary.slice(0, 45), note: "SoM screenshot sent. Call click_mark(id)." };
    } else {
      result = { ok: false, error: som.error || "SoM capture failed" };
    }
  } else if (name === "click_mark") {
    const idNum = Number(args.id);
    const mk = lastSomMarks.get(idNum);
    if (!mk) {
      result = { ok: false, error: `Unknown mark #${idNum}. Call som_screen first.` };
    } else {
      console.log(`   \x1b[36m◎ SoM #${idNum}\x1b[0m "${mk.name}" → (${mk.cx}, ${mk.cy})`);
      result = await verifiedClickAt(mk.cx, mk.cy, mk.rx, mk.ry, mk.w, mk.h, mk.name, `SoM #${idNum}`, 0, args.button, args.clicks, mk.monitor || mon, true, !inAgent);
    }
  } else if (name === "click_target") {
    const loc = await resolveTarget(String(args.target || "").trim(), String(args.label || "").trim(), mon, { shareFrame: !inAgent });
    if (!loc.ok) {
      result = { ok: false, blocked: loc.blocked, error: loc.error, ms: loc.ms };
    } else {
      console.log(`   \x1b[36m◎ ${loc.source}\x1b[0m "${loc.label}" → (${loc.px}, ${loc.py}) in ${loc.ms}ms`);
      result = await verifiedClickAt(loc.px, loc.py, loc.rx, loc.ry, loc.rw, loc.rh, loc.label, loc.source, loc.ms, args.button, args.clicks, loc.monitor || mon, loc.allowTaskbar, !inAgent);
    }
  } else if (name === "drag_target") {
    const fromDesc = String(args.from_target || "").trim();
    const toDesc = String(args.to_target || "").trim();
    const cap = await callHost("capture", { monitor: mon, maxWidth: 1280, quality: 82 });
    if (!cap.ok || !cap.data) {
      result = { ok: false, blocked: cap.blocked, error: cap.error || "Capture failed before drag" };
    } else {
      const pair = await groundDragPair(cap.data, fromDesc, toDesc);
      if (!pair.ok) {
        result = { ok: false, error: pair.error, ms: pair.ms };
      } else {
        const regX = Number(cap.regionX ?? 0), regY = Number(cap.regionY ?? 0);
        const regW = Number(cap.regionW || 1920), regH = Number(cap.regionH || 1080);
        const [fy1, fx1, fy2, fx2] = pair.from_box;
        const [ty1, tx1, ty2, tx2] = pair.to_box;
        const p1x = Math.round(regX + ((fx1 + fx2) / 2000) * regW);
        const p1y = Math.round(regY + ((fy1 + fy2) / 2000) * regH);
        const p2x = Math.round(regX + ((tx1 + tx2) / 2000) * regW);
        const p2y = Math.round(regY + ((ty1 + ty2) / 2000) * regH);
        console.log(`   \x1b[36m◎ drag\x1b[0m (${p1x},${p1y}) → (${p2x},${p2y}) in ${pair.ms}ms`);
        await callHost("snapshot_verify", { monitor: mon, mode: "save" }, 3000);
        const dr = await callHost("drag", { x1: p1x, y1: p1y, x2: p2x, y2: p2y, coordSpace: "pixel", monitor: mon });
        const after = await captureAndShare(320, 76, mon, "compare", !inAgent);
        const diff = typeof after.diff === "number" ? after.diff : 0;
        const changed = diff >= 0.8 || Boolean(after.windowChanged);
        result = {
          ...dr,
          grounderMs: pair.ms,
          verified: changed,
          changed,
          diff,
          note: changed ? "Drag verified — screen updated." : `WARNING: Screen did not change after drag (diff=${diff}). Re-check exact tile positions!`,
        };
      }
    }
  } else if (name === "point_at") {
    const loc = await resolveTarget(String(args.target || "").trim(), String(args.label || "").trim(), mon, { shareFrame: !inAgent });
    if (!loc.ok) {
      result = { ok: false, error: loc.error, ms: loc.ms };
    } else {
      console.log(`   \x1b[36m◎ ${loc.source}\x1b[0m "${loc.label}" → (${loc.px}, ${loc.py}) in ${loc.ms}ms`);
      await callHost("highlight", { x: loc.rx, y: loc.ry, w: loc.rw, h: loc.rh });
      const mv = await callHost("move", { x: loc.px, y: loc.py, coordSpace: "pixel", ghostOnly: "true", label: String(args.label || args.target || "").slice(0, 26), monitor: loc.monitor || mon });
      result = { ...mv, locator: loc.source, locatorMs: loc.ms };
    }
  } else if (name === "annotate_screen") {
    if (args.clear) {
      result = await callHost("clear_annotations", {});
    } else if (!args.target) {
      result = { ok: false, error: "Provide 'target' or set clear=true." };
    } else {
      const loc = await resolveTarget(String(args.target || "").trim(), String(args.label || "").trim(), mon, { shareFrame: false });
      if (!loc.ok) {
        result = { ok: false, error: loc.error, ms: loc.ms };
      } else {
        result = await callHost("annotate", {
          x: loc.rx, y: loc.ry, w: loc.rw, h: loc.rh,
          label: String(args.label || args.target || "").slice(0, 36),
          number: Number(args.number || 0),
          shape: String(args.shape || "box"),
          color: String(args.color || "cyan"),
          ttlMs: Number(args.ttlMs || 4500),
        });
        result.locator = loc.source;
      }
    }
  } else if (name === "read_screen_text") {
    const ocr = await callHost("ocr", { monitor: mon, query: String(args.query || "") }, 8000);
    result = ocr.ok
      ? { ok: true, text: ocr.text, lineCount: ocr.lineCount, matches: (ocr.matches || []).slice(0, 15) }
      : { ok: false, blocked: ocr.blocked, error: ocr.error || "OCR failed" };
  } else if (name === "web_search") {
    const q = String(args.query || "").trim();
    const url = `https://www.google.com/search?q=${encodeURIComponent(q)}`;
    result = await callHost("open_app", { app: url });
    const after = await captureAndShare(1500, 76, mon, "", !inAgent);
    result = { ...result, query: q, url, activeWindowAfter: after.activeWindow, note: "Google search loaded." };
  } else if (name === "list_tabs") {
    const cdp = await fetchCdpTabs();
    result = cdp.ok ? { ok: true, port: cdp.port, tabs: cdp.tabs.slice(0, 20).map((t) => ({ title: t.title, url: t.url })) } : cdp;
  } else if (name === "switch_tab") {
    result = await switchTabCdpOrVisual(args.query, mon);
  } else if (name === "close_tab") {
    result = await closeTabCdpOrVisual(args.query, mon);
  } else if (name === "open_app") {
    const app = String(args.app || "");
    result = await callHost("open_app", { app });
    await captureAndShare(/^https?:\/\//i.test(app.trim()) ? 1400 : 500, 74, mon, "", !inAgent);
  } else if (name === "search_files") {
    result = await callHost("search_files", { query: String(args.query || "") });
    await captureAndShare(500, 74, mon, "", !inAgent);
  } else if (name === "window_control") {
    const act = String(args.action || "").toLowerCase();
    const q = String(args.query || "");
    if (act === "list") result = await callHost("list_windows", {});
    else if (act === "focus") { result = await callHost("focus_window", { query: q }); await captureAndShare(300, 74, mon, "", !inAgent); }
    else if (act === "close") { result = await callHost("close_window", { query: q }); await captureAndShare(300, 74, mon, "", !inAgent); }
    else if (act === "minimize") { result = await callHost("minimize_window", { query: q }); await captureAndShare(250, 74, mon, "", !inAgent); }
    else if (act === "maximize") { result = await callHost("maximize_window", { query: q }); await captureAndShare(250, 74, mon, "", !inAgent); }
    else result = { ok: false, error: `Unknown window_control action: ${act}` };
  } else if (name === "type_text") {
    const text = String(args.text || "");
    const pressEnter = Boolean(args.pressEnter) ? "true" : "false";
    result = text.length > 60
      ? await callHost("paste_text", { text, pressEnter })
      : await callHost("type_text", { text, pressEnter });
    await captureAndShare(args.pressEnter ? 500 : 220, 74, mon, "", !inAgent);
  } else if (name === "press_key") {
    const k = String(args.keys || "").trim();
    if (/2xesc|double.?esc/i.test(k)) {
      result = { ok: false, error: "2xEsc is a user hotkey. Call quit_self to exit." };
    } else if (/^alt\+f4$/i.test(k)) {
      result = { ok: false, error: "Refused blind Alt+F4! Use window_control(action='close', query='...') or quit_self()." };
    } else {
      result = await callHost("press_key", { keys: k });
      await captureAndShare(300, 74, mon, "", !inAgent);
    }
  } else if (name === "scroll") {
    const amt = Math.max(1, Math.min(15, Math.round(Number(args.amount || 5))));
    result = await callHost("scroll", {
      x: Number(args.x ?? 500), y: Number(args.y ?? 500),
      direction: String(args.direction || "down"),
      amount: amt,
      coordSpace: "norm1000",
      monitor: mon,
    });
    await captureAndShare(220, 74, mon, "", !inAgent);
  } else if (name === "clipboard") {
    const act = String(args.action || "get").toLowerCase();
    result = act === "set" ? await callHost("set_clipboard", { text: String(args.text || "") }) : await callHost("get_clipboard", {});
  } else if (name === "system_control") {
    const act = String(args.action || "").toLowerCase();
    if (act === "lock_pc") {
      hud("Confirm", "Click Confirm on HUD to lock PC");
      const gate = await callHost("confirm_action", { title: "Lock PC", detail: "PC Pilot wants to lock your Windows session.", timeoutSecs: 15 }, 20000);
      if (!gate.ok || !gate.approved) {
        result = { ok: false, error: `Lock PC cancelled (${gate.reason || "denied"}).` };
      } else {
        result = await callHost("system_control", { action: act });
      }
    } else {
      result = await callHost("system_control", { action: act });
    }
  } else if (name === "system_info") {
    const [info, mons] = await Promise.all([callHost("system_info", {}), callHost("list_monitors", {})]);
    result = { ...info, monitors: mons.monitors || [], sessionCostUsd: Number(sessionCostUsd.toFixed(4)), logFile: logPath };
  } else if (name === "pc_audit") {
    const audit = await callHost("pc_audit", {}, 15000);
    result = { ...audit, weeklyPcPilotUsage: computeWeeklyUsageStats(), sessionCostUsd: Number(sessionCostUsd.toFixed(4)) };
  } else if (name === "kill_process") {
    const procName = String(args.name || "").trim();
    hud("Confirm", `Confirm closing ${procName}`);
    const gate = await callHost("confirm_action", { title: "Free RAM / Kill Process", detail: `Force-close "${procName}" to free memory? Unsaved work in that app may be lost.`, timeoutSecs: 15 }, 20000);
    if (!gate.ok || !gate.approved) {
      result = { ok: false, error: `Cancelled killing ${procName} (${gate.reason || "denied"}).` };
    } else {
      result = await callHost("kill_process", { name: procName });
    }
  } else if (name === "save_screenshot") {
    result = await callHost("save_screenshot", { monitor: mon });
  } else if (name === "set_timer") {
    const secs = Math.max(1, Math.min(3600, Number(args.seconds || 60)));
    const label = String(args.label || "Timer");
    setTimeout(() => {
      console.log(`\x1b[32m⏰ Timer finished:\x1b[0m ${label}`);
      hud("Speaking", `⏰ ${label} is done!`);
      sendWs({ realtimeInput: { text: `[System alert: The user's ${secs}-second timer labeled "${label}" just finished! Speak a brief friendly alert now.]` } });
    }, secs * 1000);
    result = { ok: true, seconds: secs, label };
  } else if (name === "wait") {
    result = await callHost("wait", { ms: Number(args.ms || 500) });
    await captureAndShare(0, 74, mon, "", !inAgent);
  } else if (name === "quit_self") {
    result = { ok: true, message: "Shutting down PC Pilot cleanly after saying goodbye." };
    setTimeout(() => {
      const waitMs = Math.max(800, Math.min(4500, audioEndAt - Date.now() + 400));
      setTimeout(shutdown, waitMs);
    }, 300);
  } else {
    result = { ok: false, error: `Unknown tool: ${name}` };
  }

  logEvent("tool", { name, args, ok: Boolean(result.ok), ms: Date.now() - t0, locator: result.locator, verified: result.verified, diff: result.diff, error: result.error });

  if (!inAgent) {
    const hint = recordAction(name, args, result);
    if (hint) result.loopWarning = hint;
    console.log(`   \x1b[${result.ok ? "32m✓" : "31m✗"}\x1b[0m ${JSON.stringify(result).slice(0, 260)}`);
    isActing = false;
    if (!isMuted && !isSpeaking) hud("Listening", "Ready — keep talking");
  }
  return result;
}

function connectGemini(isReconnect = false) {
  if (shuttingDown) return;
  wsReady = false;
  lastLiveInTok = 0;
  lastLiveOutTok = 0;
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

    if (msg.usageMetadata) addUsage(msg.usageMetadata, true);

    if (msg.setupComplete) {
      wsReady = true;
      readyAt = Date.now();
      hud("Listening", "Speak anytime • F7 live • F8 echo • F9 mute");
      console.log(
        `\x1b[36m● PC Pilot v${VERSION} online:\x1b[0m ${MODEL} (${VOICE}) | Dynamic Island + Jarvis Vitals + Agent Mode + Warm OCR`
      );
      if (logPath) console.log(`\x1b[90m  Session log: ${logPath}\x1b[0m`);
      await captureAndShare(0, 72);
      startVisionWatchdog();
      if (isReconnect && recentActions.length) {
        const recap = recentActions.map((a) => `${a.name}(${a.ok ? "ok" : "fail"})`).join(", ");
        sendWs({ realtimeInput: { text: `[System: Session reconnected. Recent actions: ${recap}. Wait quietly.]` } });
      }
      return;
    }

    if (msg.goAway) {
      console.log("\x1b[90m↻ Refreshing live session...\x1b[0m");
      try { ws.close(); } catch {}
      return;
    }

    if (msg.toolCall?.functionCalls?.length) {
      // Strict FIFO serialized queue: prevents rapid multi-tool batches (e.g. switch_tab + Ctrl+W, open_app + type_text) from racing out of order!
      const calls = msg.toolCall.functionCalls;
      toolQueue = toolQueue
        .then(async () => {
          if (shuttingDown) return;
          const responses = [];
          for (const call of calls) {
            const res = await executeTool(call);
            responses.push({ id: call.id, name: call.name, response: res });
          }
          sendWs({ toolResponse: { functionResponses: responses } });
        })
        .catch((err) => {
          console.log("\x1b[31mTool queue error:\x1b[0m", err?.message || err);
        });
      return;
    }

    const sc = msg.serverContent;
    if (!sc) return;

    if (sc.interrupted) {
      sendHost({ op: "clear_audio" });
      audioEndAt = 0;
      isSpeaking = false;
      if (activeTaskAbort) { activeTaskAbort.abort(); console.log("\x1b[33m■ Agent task interrupted by voice\x1b[0m"); }
      if (modelBuf.trim()) {
        printModelLine(modelBuf, " \x1b[90m(interrupted)\x1b[0m");
        modelBuf = "";
      }
      if (!isMuted) hud("Listening", "Listening...");
    }

    if (sc.inputTranscription?.text) {
      userBuf += sc.inputTranscription.text;
      hud("Listening", `You: ${userBuf.trim()}`);
      if (activeTaskAbort && /\b(stop|cancel|abort|halt)\b/i.test(userBuf)) {
        activeTaskAbort.abort();
      }
    }

    if (sc.outputTranscription?.text) {
      if (userBuf.trim()) {
        console.log(`\x1b[36mYou:\x1b[0m ${userBuf.trim()}`);
        logEvent("user_speech", { text: userBuf.trim() });
        userBuf = "";
      }
      modelBuf += sc.outputTranscription.text;
      hud("Speaking", modelBuf.trim());
    }

    if (sc.modelTurn?.parts) {
      if (userBuf.trim()) {
        console.log(`\x1b[36mYou:\x1b[0m ${userBuf.trim()}`);
        logEvent("user_speech", { text: userBuf.trim() });
        userBuf = "";
      }
      for (const p of sc.modelTurn.parts) {
        if (p.inlineData?.data && (p.inlineData.mimeType || "").startsWith("audio/pcm")) {
          isSpeaking = true;
          const bytes = Math.floor((p.inlineData.data.length * 3) / 4);
          audioEndAt = Math.max(audioEndAt, Date.now()) + (bytes / 48000) * 1000;
          sendHost({ op: "play", data: p.inlineData.data });
          const nowOut = Date.now();
          if (nowOut - lastOutLevelAt > 50) {
            lastOutLevelAt = nowOut;
            const buf = Buffer.from(p.inlineData.data, "base64");
            let peak = 0;
            const step = Math.max(2, Math.floor(buf.length / 256) * 2);
            for (let i = 0; i + 1 < buf.length; i += step) {
              const s = Math.abs(buf.readInt16LE(i));
              if (s > peak) peak = s;
            }
            sendHost({ op: "out_level", value: Math.min(1, peak / 14000) });
          }
        }
      }
    }

    if (sc.turnComplete) {
      if (userBuf.trim()) {
        console.log(`\x1b[36mYou:\x1b[0m ${userBuf.trim()}`);
        logEvent("user_speech", { text: userBuf.trim() });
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
    const mons = Array.isArray(msg.monitors) ? msg.monitors : [];
    screenInfo = { width: msg.width, height: msg.height, monitors: mons };
    sendHost({ op: "ghost_config", enabled: ghostCursor ? "true" : "false" });
    console.log(
      `\x1b[90mHost ready: v${msg.version || VERSION} | ${msg.width}×${msg.height} (${mons.length || 1} monitor${mons.length === 1 ? "" : "s"}) | Mic: ${msg.mic ? "OK" : "MISSING"} | Speaker: ${msg.spk ? "OK" : "MISSING"} | Indexed apps: ${msg.indexedApps} | Echo: ON (F8) | Live vision: ${liveVision ? "ON" : "OFF"} (F7)\x1b[0m`
    );
    logEvent("host_ready", { version: msg.version, width: msg.width, height: msg.height, monitors: mons.length, apps: msg.indexedApps });
    if (!msg.mic) console.log("\x1b[31mWarning: microphone failed to open!\x1b[0m");
    connectGemini(false);
  } else if (msg.type === "audio") {
    const now = Date.now();
    const peak = msg.peak || 0;
    if (now - lastLevelAt > 50) {
      lastLevelAt = now;
      sendHost({ op: "level", source: "mic", value: Math.min(1, peak / 14000) });
    }
    if (!wsReady || isMuted) return;
    // 600ms startup mic warmup prevents fan/click hallucinations (like "caíste")
    if (now - readyAt < 600) return;
    if (echoGuard && now < audioEndAt + 250 && peak < 9500) return;
    sendWs({ realtimeInput: { audio: { mimeType: "audio/pcm;rate=16000", data: msg.data } } });
  } else if (msg.type === "vitals") {
    latestVitals = msg;
    const now = Date.now();
    const cpu = Number(msg.cpuPercent || 0);
    const ram = Number(msg.ramPercent || 0);
    const batt = typeof msg.batteryPercent === "number" ? msg.batteryPercent : -1;
    const charging = Boolean(msg.charging);
    const topApps = Array.isArray(msg.topRamApps) ? msg.topRamApps : [];
    const topStr = topApps.slice(0, 3).map((a) => `${a.name} (${a.mb}MB)`).join(", ");

    // Feed initial Jarvis system snapshot silently once ready
    if (wsReady && !vitalsSeeded) {
      vitalsSeeded = true;
      logEvent("vitals_initial", { cpu, ram, ramUsedGb: msg.ramUsedGb, ramTotalGb: msg.ramTotalGb, batt, charging, topApps: topApps.slice(0, 5), openCount: msg.openWindowCount });
      sendWs({
        realtimeInput: {
          text: `[Silent Jarvis vitals context — do NOT speak unless asked: Local time ${msg.localTime}, CPU ${cpu}%, RAM ${ram}% (${msg.ramUsedGb}/${msg.ramTotalGb} GB), Battery ${batt >= 0 ? batt + "%" + (charging ? " charging" : " unplugged") : "desktop"}, Top RAM apps: ${topStr}, Open windows: ${msg.openWindowCount}.]`,
        },
      });
    }

    // Proactive Jarvis Alerts (with smart cooldowns so never annoying!)
    if (wsReady && !isActing && !isSpeaking && !isMuted && now - readyAt > 8000) {
      // 1. Low battery alert (20% and urgent 10%)
      if (batt > 0 && !charging) {
        if (batt <= 10 && lastBattAlertLevel > 10) {
          lastBattAlertLevel = 10;
          console.log(`\x1b[31m🔋 Jarvis alert: Battery critical (${batt}%)\x1b[0m`);
          logEvent("jarvis_alert", { kind: "battery_critical", batt });
          sendWs({ realtimeInput: { text: `[Proactive Jarvis alert: Battery is critically low at ${batt}% and unplugged! Give a brief 1-sentence heads-up to plug in.]` } });
        } else if (batt <= 20 && lastBattAlertLevel > 20) {
          lastBattAlertLevel = 20;
          console.log(`\x1b[33m🔋 Jarvis alert: Battery low (${batt}%)\x1b[0m`);
          logEvent("jarvis_alert", { kind: "battery_low", batt });
          sendWs({ realtimeInput: { text: `[Proactive Jarvis alert: Battery just dropped to ${batt}% unplugged. Give a short friendly heads-up.]` } });
        }
      } else if (charging && batt > 25) {
        lastBattAlertLevel = 100;
      }

      // 2. Sustained High RAM (>= 88% for 9s, 5-min cooldown)
      if (ram >= 88) highRamStreak++; else highRamStreak = 0;
      if (highRamStreak >= 3 && now - lastRamAlertAt > 300000) {
        lastRamAlertAt = now;
        highRamStreak = 0;
        const hog = topApps[0] ? `${topApps[0].name} using ${topApps[0].mb} MB` : "multiple apps";
        console.log(`\x1b[33m🧠 Jarvis alert: High RAM ${ram}% (${hog})\x1b[0m`);
        logEvent("jarvis_alert", { kind: "high_ram", ram, hog });
        sendWs({ realtimeInput: { text: `[Proactive Jarvis alert: RAM usage is high at ${ram}% (${msg.ramUsedGb}/${msg.ramTotalGb} GB). Biggest consumer is ${hog}. Give a concise 1-sentence heads-up and offer to close unused apps.]` } });
      }

      // 3. Sustained High CPU (>= 92% for 15s, 5-min cooldown)
      if (cpu >= 92) highCpuStreak++; else highCpuStreak = 0;
      if (highCpuStreak >= 5 && now - lastCpuAlertAt > 300000) {
        lastCpuAlertAt = now;
        highCpuStreak = 0;
        console.log(`\x1b[33m🔥 Jarvis alert: Sustained high CPU (${cpu}%)\x1b[0m`);
        logEvent("jarvis_alert", { kind: "high_cpu", cpu });
        sendWs({ realtimeInput: { text: `[Proactive Jarvis alert: CPU has been pinned at ${cpu}% for 15 seconds. Give a brief heads-up.]` } });
      }
    }
  } else if (msg.type === "reply") {
    const fn = pending.get(msg.id);
    if (fn) {
      pending.delete(msg.id);
      fn(msg.result);
    }
  } else if (msg.type === "hotkey") {
    if (msg.name === "double_esc") {
      console.log("\x1b[31m■ Stopped (double-Esc)\x1b[0m");
      isSpeaking = false;
      audioEndAt = 0;
      if (activeTaskAbort) activeTaskAbort.abort();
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
  logEvent("user_typed", { text: txt });
  sendWs({ realtimeInput: { text: txt } });
});

function shutdown() {
  if (shuttingDown) return;
  shuttingDown = true;
  if (visionTimer) clearInterval(visionTimer);
  if (activeTaskAbort) activeTaskAbort.abort();
  logEvent("shutdown", { sessionCostUsd: Number(sessionCostUsd.toFixed(4)), totalInputTokens, totalOutputTokens });
  try { logStream?.end(); } catch {}
  console.log(`\x1b[90mShutting down PC Pilot v${VERSION} (est. session cost: $${sessionCostUsd.toFixed(4)})...\x1b[0m`);
  try { ws?.close(); } catch {}
  try { sendHost({ op: "quit" }); } catch {}
  setTimeout(() => process.exit(0), 250);
}

process.on("SIGINT", shutdown);
host.on("exit", () => {
  if (!shuttingDown) {
    shuttingDown = true;
    if (visionTimer) clearInterval(visionTimer);
    try { logStream?.end(); } catch {}
    process.exit(0);
  }
});
