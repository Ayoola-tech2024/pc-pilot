# PC Pilot

[![Build Windows](https://github.com/Ayoola-tech2024/pc-pilot/actions/workflows/build.yml/badge.svg)](https://github.com/Ayoola-tech2024/pc-pilot/actions/workflows/build.yml)
[![Latest Release](https://img.shields.io/github/v/release/Ayoola-tech2024/pc-pilot?color=0ea5e9)](https://github.com/Ayoola-tech2024/pc-pilot/releases/latest)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078d4)](https://github.com/Ayoola-tech2024/pc-pilot/releases/latest)
[![Dependencies](https://img.shields.io/badge/npm%20%2F%20pip%20deps-0-22c55e)](#why-pc-pilot)
[![License: MIT](https://img.shields.io/badge/License-MIT-slate)](LICENSE)

A tiny, zero-dependency **Windows live voice + vision desktop assistant** powered by **Gemini 4 Live**, native **Windows UI Automation**, **Set-of-Marks (SoM)** tags, **ghost cursor visual presence**, and **offline Windows OCR**.

Talk naturally to control your PC — open apps, switch windows, search files, click accurately across multiple mixed-DPI monitors, batch multi-step workflows, and get guided callouts with a floating waveform HUD pill.

## Why PC Pilot?

| Feature | PC Pilot v1.5 | Cloud / Python Agents |
| --- | --- | --- |
| **Dependencies** | **0 npm packages, 0 Python/pip** (Node 22 + built-in `csc.exe`) | Heavy Python venv, Playwright, OpenCV |
| **Native helper size** | **~99 KB host + 15.5 KB GUI setup** | Hundreds of MB |
| **Jarvis Dynamic Island** | **Draggable frosted-glass Dynamic Island** (Acrylic blur, auto-expands on hover/speech/action, top-center dock never blocks `— □ ×`, double-click to re-center) | Static blocking box / none |
| **Live PC Vitals** | **Automatic 3s native Win32 telemetry:** CPU %, RAM GB/%, Top 8 RAM hogs, battery + charging, clock, open windows + **proactive Jarvis alerts** + Confirm-gated `kill_process` | None |
| **Agent autonomy** | **`run_task`** continuous `observe → think → act → verify` loop w/ live voice interrupt | 1-step chatbot |
| **Click & drag accuracy** | **4-tier:** UIA (`~50 ms`) → **Warm Offline OCR (`~274 ms`, multi-word span, 0 API cost)** → Vision w/ failover → Tiny-icon Zoom + Taskbar guard + grounded `drag_target` | Single slow vision pass |
| **Safety & privacy** | Click-only HUD **Confirm/Cancel card**, password manager & password-field blackout, `WDA_EXCLUDEFROMCAPTURE`, user-only NTFS key ACL | Often cloud-proxied |
| **Browser & audit** | **Top-strip `72px` fast tab OCR + middle-click `close_tab`**, optional Chromium **CDP `<30 ms` tab control**, **real `pc_audit`** (drives, installed apps, Wi-Fi, 7-day usage), accurate delta `$` cost HUD | Blind clicks, hallucinated audits |

## What's New in v1.5.0 (Surgical Speed, Real PC Audit & Zero Race Conditions)

- **Serialized FIFO Tool Queue** — eliminates concurrent WebSocket tool races so rapid multi-tool commands (closing multiple tabs, opening Notepad + typing multiple lines) execute strictly in order with zero clipboard or focus collisions.
- **Top-Strip `72px` Tab Switching & Dedicated `close_tab`** — `switch_tab` and `close_tab` scan ONLY the top `72px` tab bar (`~15×` fewer pixels = ultra-fast OCR even at 95% RAM, impossible to click page body!), and `close_tab` uses CDP `/json/close` (`<20 ms`) or surgical middle-click on that exact tab.
- **Real `pc_audit` + Live Wi-Fi Telemetry (Zero Hallucinations)** — real disk drives (`DriveInfo` free/used GB), real installed software list (Uninstall Registry + Start Menu), real Desktop/Downloads/Documents file overview, CPU/OS/uptime, live Wi-Fi SSID/signal/link speed (`system_info` & `pc_audit`), and real 7-day PC Pilot usage stats aggregated from local JSONL logs.
- **Reliable `open_app` Focus + Honest `type_text` & UIPI Checks** — `open_app` polls until the launched app actually takes foreground (or actively focuses it); `type_text`/`paste_text` inspects UIA focused control and warns if typing into a non-editable element; `window_control` verifies `IsZoomed`/`IsIconic`/`IsWindow` and honestly reports Windows UIPI blocks on elevated apps like Task Manager.
- **Faster Full-Screen OCR + Fuzzy Multi-Word Match** — full-screen warm OCR downscales to `1280px` (`~2.2×` faster under heavy RAM load) with fuzzy token overlap fallback for longer labels.
- **Fixed Delta Session Cost & Single-Instance Guard** — fixes Gemini Live cumulative `promptTokenCount` double-counting (`$2.04` bug), leans ambient Live Vision (`3.5s` / `960px` / threshold `10`), and blocks duplicate PC Pilot windows from launching simultaneously in `start.ps1`.

## Previous Highlights (v1.4.0 — Jarvis Dynamic Island)

- **Draggable Glassmorphism Dynamic Island** — docked **top-center** (completely clear of top-right `— □ ×` window buttons!), backed by Windows Acrylic blur-behind + specular glass sheen. Drag it anywhere across monitors and double-click to snap back. Smoothly expands on hover, speech, or actions to reveal live transcript + `#1 RAM hog` + 14-bar dual-color waveform.
- **Automatic Real-Time Jarvis Vitals Monitor** — zero-lag Win32 sampler (`GetSystemTimes`, `GlobalMemoryStatusEx`, `PowerStatus`, grouped `Process` RAM) refreshes every 3s: shows live **CPU% · RAM% · Battery% · Clock** right inside the glass island.
- **Proactive Jarvis Alerts** — speaks a concise heads-up automatically if battery drops `≤ 20%` / `≤ 10%` unplugged, RAM stays `≥ 88%` (naming the #1 RAM hog), or CPU pins `≥ 92%`.
- **Full Jarvis Status Briefing & Safe `kill_process`** — ask *"Jarvis status report"* or *"what's eating my RAM?"* for exact CPU/RAM/top memory hogs/open apps/time/battery, and free RAM safely via click-only Confirm-gated `kill_process`.

## Previous Highlights (v1.3.0)

- **Autonomous Agent Mode (`run_task`)** — executes multi-step goals (puzzles, research, navigation, drafting) in a continuous `observe → think → act → verify` loop with diff-based stuck-loop detection and instant voice/`2×Esc` interruption.
- **Warm Offline OCR-First Clicking (`~274 ms`, 0 API cost)** — persistent pre-warmed WinRT OCR worker with tight multi-word phrase bounding boxes (`"Ask anything"`, `"New Conversation"`) promoted to Tier 1.5 before Vision.
- **Grounded Dual-Point `drag_target`** — locates both start & destination items in one fast call with before/after diff verification (no more raw guessed drag coordinates).
- **Fixed Taskbar Misclicks & Zoom Latency** — zoom crop now triggers only on genuinely tiny targets (`w < 75 && h < 75`), respects monitor `workArea`, and rejects accidental taskbar clicks (`verified: false`).
- **Grounder Failover & Scroll Clamp** — `4.8 s` timeout + automatic failover (`gemini-3.1-flash-lite` → `gemini-3.5-flash-lite` → `gemini-flash-latest`) eliminates `15 s` high-demand hangs; `scroll` safely clamped to `1..15` notches.
- **Safety Gates, Privacy Shield & Cost HUD** — click-only top-right **`Confirm / Cancel`** card (capture-excluded!), automatic password-manager & password-field capture blackout, live `$` cost readout on the HUD pill, optional `PC_PILOT_MAX_COST_USD` cap, and local JSONL audit logs in `%USERPROFILE%\.config\pc-pilot\logs\`.
- **Optional Chromium CDP Tab Control** — `list_tabs` & `switch_tab` switch tabs in `<30 ms` when Chrome/Edge/ego exposes a debugging port (with OCR/vision fallback).
- **Lean 23-tool Surface & Startup Noise Guard** — consolidated from 34 tools + `600 ms` mic warmup prevents boot-time noise hallucinations.

## Previous Highlights (v1.2.0)

- **Ghost Cursor + Glowing Bezier Trail** — true 32-bit per-pixel ARGB (`UpdateLayeredWindow`) AI pointer glides along a smooth cubic Bezier arc with a fading glow ribbon and rounded action pill (zero black fringes, and `point_at` never steals your real mouse).
- **14-Bar Rolling Waveform HUD + Clickable Controls** — cyan bars for your mic input, violet bars for AI voice output, plus DPI-crisp non-focus-stealing **Mute** and **Stop** buttons docked on your active monitor.
- **Guide Annotations (`annotate_screen`)** — numbered callout badges with **box**, **circle**, or **arrow** shapes to visually teach you where to click without touching your mouse.
- **Set-of-Marks (`som_screen` + `click_mark`)** — draws crisp numbered tags on interactive UIA controls for instant `0 px` 1-shot clicking.
- **Cursor-Free UIA Patterns (`uia_action`)** — `InvokePattern`, `TogglePattern`, `SelectionItemPattern`, `ExpandCollapsePattern`, and `ValuePattern` without stealing your mouse cursor.
- **Per-Monitor DPI v2 & Multi-Monitor** — `list_monitors`, negative secondary-monitor coordinates, and accurate mixed-DPI scaling (`100%`, `125%`, `150%`, `200%`).
- **Post-Click Auto-Verify** — fast zero-JPEG `snapshot_verify` + `LockBits` luminance diff + foreground window check catches missed clicks before the model hallucinates success.
- **Action Batching (`batch_actions`)** — execute keyboard/window/UIA sequences in one turn with a single post-batch screenshot.
- **Offline Windows OCR (`read_screen_text`)** — zero-dependency built-in Windows 10/11 WinRT OCR (0 API tokens) that also acts as a fallback click locator for canvas/Electron/remote apps.

## Try Saying

| You say | What PC Pilot does |
| --- | --- |
| *"Show me where the export button is"* | Glides the glowing ghost cursor or draws a numbered Guide arrow — without touching your mouse |
| *"Search Google for Rust async tutorials"* | Opens Google directly in your preferred browser (never Bing) and reads the screen |
| *"Tag all buttons on screen, then click #4"* | Runs `som_screen` → `click_mark(4)` with `0 px` UIA precision |
| *"Switch to VS Code, paste this, and press Enter"* | Chains all steps in a single `batch_actions` call with one post-batch screenshot |
| *"Read the text inside that screenshot"* | Runs free offline Windows WinRT OCR (0 API tokens) |
| *"Close Notepad"* / *"Close yourself"* | Sends surgical `WM_CLOSE` (never blind `Alt+F4`) or runs clean `quit_self` |

## Requirements

- **Windows 10 or Windows 11** (`x64`)
- **Node.js 22+** (built-in `WebSocket` and `fetch`) — https://nodejs.org/
- A **Gemini API key** with Live API access — https://aistudio.google.com/apikey
- Working microphone & speakers/headphones

## Quick Setup (Double-click — No Git Required!)

1. Install **Node.js 22+** from https://nodejs.org/ (if you don't already have it).
2. Download the latest **`PC-Pilot-v*-win-x64.zip`** from [Releases](https://github.com/Ayoola-tech2024/pc-pilot/releases/latest) and **extract the whole folder**.
3. Double-click **`PC-Pilot-Setup.exe`**:
   - Paste your [Gemini API key](https://aistudio.google.com/apikey) (saved privately to `%USERPROFILE%\.config\pc-pilot\env` with user-only NTFS ACL permissions).
   - Pick your preferred browser and voice.
   - Click **`Save & Launch PC Pilot`** — it creates the **`PC Pilot Live Voice`** Desktop shortcut and launches immediately.

### Or build from source

```powershell
git clone https://github.com/Ayoola-tech2024/pc-pilot.git
cd pc-pilot
powershell -ExecutionPolicy Bypass -File .\setup.ps1
```

## Controls

| Control | Action |
| --- | --- |
| **Just speak** (or type in terminal) | Natural voice conversation & desktop actions |
| **`F7`** | Toggle Smart Live Vision (change-detected, 0 tokens when static) |
| **`F8`** | Toggle Echo Guard (ON = speaker mode, OFF = headphones mode) |
| **`F9`** | Mute / unmute microphone |
| **`Esc` twice** | Instant audio stop / barge-in |
| **`quit`** | Exit cleanly |

## Optional Environment Variables

Set these in `%USERPROFILE%\.config\pc-pilot\env` (or your shell):

```env
GEMINI_API_KEY=your_key_here
PC_PILOT_MODEL=gemini-4-live
PC_PILOT_GROUNDER=gemini-3.1-flash-lite
PC_PILOT_VOICE=Aoede
PC_PILOT_BROWSER=default
PC_PILOT_LIVE_VISION=true
PC_PILOT_GHOST_CURSOR=true
PC_PILOT_MONITOR=active
PC_PILOT_OCR_FALLBACK=true
```

## Project Layout

```text
pc-pilot/
├── pc_pilot_host.cs   # Native C# 5 host (WinMM audio, HUD waveform, ghost cursor, annotations, SoM, OCR, UIA, capture)
├── pc-pilot.mjs       # Node 22 Gemini 4 Live controller, 4-tier clicker, batcher, auto-verify, planner
├── setup_gui.cs       # Dark-mode native GUI setup & launcher (PC-Pilot-Setup.exe)
├── setup.ps1          # CLI compiler, private API key setup, Desktop shortcut creator
├── start.ps1          # Clean launcher (auto-compiles host if missing)
├── .github/workflows/ # Automated Windows CI build (csc.exe + Node 22) & release packaging
├── .env.example       # Template for optional config
├── CONTRIBUTING.md    # How to contribute & C# 5 build constraints
├── SECURITY.md        # Key storage, safety guardrails & reporting
└── package.json       # Metadata (zero dependencies)
```

## Safety Notes

- Your API key is stored locally outside the repo in `%USERPROFILE%\.config\pc-pilot\env` with user-only NTFS permissions.
- Blind `Alt+F4` and `2xEsc` tool calls are blocked in code — closing apps uses surgical `WM_CLOSE` via `close_window`, and closing PC Pilot itself uses `quit_self`.
- PC Pilot asks for spoken confirmation before destructive or irreversible actions (deleting files, sending messages/emails, locking PC, payments, passwords).
- See [SECURITY.md](SECURITY.md) for full details and vulnerability reporting.

## License

MIT
