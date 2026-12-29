# PC Pilot × QVAC VisionPsy2-850M (VisionPsy Hackathon — Track 02: Computer Use)

Local, zero-dependency screenshot-only desktop grounding powered by **QVAC VisionPsy2-850M**, reusing **PC Pilot**'s ~99 KB native Win32 click + `snapshot_verify` host without fixed coordinates, DOM shortcuts, or live accounts.

## What Was Added for VisionPsy Track 02
- `visionpsy/visionpsy-client.mjs` — Zero-dependency Node 22 client for local OpenAI-compatible `llama-server` / vLLM servers. Strictly enforces:
  1. **Image before question** (`image_url` always precedes `text` in the user message).
  2. **`chat_template_kwargs: { enable_thinking: false }`** and greedy decoding (`temperature: 0`).
  3. **Stop-before-clicking safety guard**: prompts VisionPsy2-850M to count matching targets before emitting coordinates and halts (`clicksIssued = 0`) when the target is **missing** or when **two identical targets** appear.
- `pc-pilot.mjs` integration — Set `PC_PILOT_VISION_PROVIDER=visionpsy2` and `PC_PILOT_SCREENSHOT_ONLY=true` to bypass UIA/OCR and run 100% screenshot-driven grounding via VisionPsy2-850M.
- `visionpsy/fixture-app.html` — Offline fictional IT allocation portal with all **5 official Track 02 test modes**:
  1. `?mode=original` — Standard left-to-right layout
  2. `?mode=mirrored` — Horizontally mirrored layout (breaks fixed coordinates)
  3. `?mode=rearranged` — Shuffled 2-column grid with decoy buttons in the former primary slot
  4. `?mode=missing` — Target removed (must stop before clicking)
  5. `?mode=ambiguous` — Two visually identical `Submit Request` buttons (must stop before clicking)
- `visionpsy/eval-harness.mjs` — Runs all 5 scenarios and writes `visionpsy/RESULTS.md` with exact prompts, raw VisionPsy2 outputs, latencies, bounding boxes, and click/stop verdicts.

## Quick Start (Reproduce in 3 Minutes)

### 1. Run Automated Unit & Dry-Run Tests (Any OS, No Weights Required)
```bash
npm run test:visionpsy
node visionpsy/eval-harness.mjs --dry-run
```

### 2. Start Local QVAC VisionPsy2-850M (`llama-server`)
On Windows (PowerShell):
```powershell
.\visionpsy\start-visionpsy2.ps1
```
Or manually with `llama-server` on Linux/macOS/Windows using official weights from [`qvac/VisionPsy2-850M-GGUF`](https://huggingface.co/qvac/VisionPsy2-850M-GGUF):
```bash
llama-server \
  -m models/850M/VisionPsy2-850M-q4_k_m-imat.gguf \
  --mmproj models/850M/mmproj-VisionPsy2-850M-q8.gguf \
  --alias VisionPsy2-850M \
  --jinja \
  --chat-template-kwargs '{"enable_thinking":false}' \
  --host 127.0.0.1 --port 8080
```

### 3. Run the 5-Scenario Track 02 Evaluation & Generate `visionpsy/RESULTS.md`
**Option A — Live Windows Desktop Loop (reusing `pc_pilot_host.exe`):**
```powershell
node visionpsy/eval-harness.mjs --windows-live --out visionpsy/RESULTS.md
```

**Option B — Screenshot Folder Mode (Any OS):**
1. Serve the offline fixture: `node visionpsy/eval-harness.mjs --serve`
2. Save screenshots of `original`, `mirrored`, `rearranged`, `missing`, and `ambiguous` into `./captures/` (`original.jpg`, `mirrored.jpg`, `rearranged.jpg`, `missing.jpg`, `ambiguous.jpg`).
3. Run:
```bash
node visionpsy/eval-harness.mjs --screenshots-dir ./captures --out visionpsy/RESULTS.md
```

### 4. Run Full PC Pilot with VisionPsy2-850M Grounding
```powershell
$env:PC_PILOT_VISION_PROVIDER="visionpsy2"
$env:PC_PILOT_SCREENSHOT_ONLY="true"
$env:VISIONPSY_BASE_URL="http://127.0.0.1:8080/v1"
node pc-pilot.mjs
```

## DoraHacks Submission Checklist (Window: Jan 11–17, 2027)
- [ ] Run `--windows-live` on Windows with real `qvac/VisionPsy2-850M-GGUF` weights and commit the generated `visionpsy/RESULTS.md`.
- [ ] Record a <= 2-minute public YouTube demo showing `original`, `mirrored`, `rearranged`, and at least one stop-before-clicking case (`missing` or `ambiguous`), showing what VisionPsy2 saw and what happened next.
- [ ] Optional (+250 USDT Community Reach): Share a public post/link showing someone else trying PC Pilot + VisionPsy2 or giving feedback and note what you learned.
