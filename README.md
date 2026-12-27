# PC Pilot

A tiny, zero-dependency **Windows live voice + vision desktop assistant** powered by **Gemini 4 Live**, native **Windows UI Automation**, and **two-pass zoom-crop click grounding**.

Talk naturally to control your PC â€” open any app, switch windows, search files, click accurately, type, scroll, and plan multi-step tasks with a live floating HUD pill and smooth animated cursor.

## Why PC Pilot?

- **Zero npm packages & zero Python needed** â€” just Node.js (`v22+`) + Windows' built-in C# compiler (`csc.exe`).
- **40 KB native Windows helper** (`pc_pilot_host.exe`) for real-time `16 kHz` mic capture, `24 kHz` speaker playback with instant barge-in, DPI-aware HUD-excluded screen capture (`WDA_EXCLUDEFROMCAPTURE`), UI Automation, smooth cursor glide + click ripple, target lock-on highlight box, and Unicode `SendInput` typing.
- **3-Tier Precision Clicking**:
  1. **Native Windows UI Automation** (`~50 ms`, `0 px` error) when a control has a matching text label.
  2. **Dedicated vision grounder** (`gemini-3.1-flash-lite`, `~1.0â€“1.3 s`) on a fresh screenshot right before every click.
  3. **Auto high-res zoom crop** for small/dense icons and buttons.
- **Multi-step planner** (`think_and_plan`) that inspects your screen, open windows, and visible UI controls before tricky tasks.
- **No annoying mouse-bump kills** â€” moving your mouse will NOT crash or pause your session.
- **Acoustic echo guard (`F8`)** so laptop speakers don't make it talk to itself, plus `F9` mute and double-`Esc` instant audio stop.
- **Auto-indexes all installed Start Menu apps** on startup.

## Requirements

- **Windows 10 or Windows 11** (`x64`)
- **Node.js 22+** (uses built-in `WebSocket` and `fetch`) â€” https://nodejs.org/
- A **Gemini API key** with Live API access â€” https://aistudio.google.com/apikey
- Working microphone & speakers/headphones

## Quick Setup (Double-click â€” No Git Required!)

1. Install **Node.js 22+** (if you don't already have it) from https://nodejs.org/.
2. Download **`PC-Pilot-v1.1.0-win-x64.zip`** from the [Latest Release](https://github.com/Ayoola-tech2024/pc-pilot/releases/latest) and **extract the whole folder**.
3. Double-click **`PC-Pilot-Setup.exe`**.
   - Paste your [Gemini API key](https://aistudio.google.com/apikey) (hidden input, saved privately to `%USERPROFILE%\.config\pc-pilot\env` with user-only permissions).
   - Pick your preferred browser & voice.
   - Click **`Save & Launch PC Pilot`** â€” it creates the **`PC Pilot Live Voice`** Desktop shortcut and starts immediately!

*(From then on, just double-click **`PC Pilot Live Voice`** on your Desktop.)*

### Or set up from source (developers)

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
```

- Set `PC_PILOT_BROWSER=ego` (or `chrome`, `edge`, `brave`, `firefox`) to make URLs open in your preferred browser.

## Project Layout

```text
pc-pilot/
â”œâ”€â”€ pc_pilot_host.cs   # Native Windows host (audio, HUD, UIA, capture, input, app launcher)
â”œâ”€â”€ pc-pilot.mjs       # Gemini 4 Live WebSocket controller, 3-tier clicker, planner, echo guard
â”œâ”€â”€ setup.ps1          # One-click compiler, private API key setup, Desktop shortcut creator
â”œâ”€â”€ start.ps1          # Clean launcher (auto-compiles host if missing)
â”œâ”€â”€ .env.example       # Template for optional config
â””â”€â”€ package.json       # Metadata (zero dependencies)
```

## Safety Notes

- Your API key is stored locally outside the repo in `%USERPROFILE%\.config\pc-pilot\env` with user-only file permissions.
- PC Pilot asks for spoken confirmation before destructive or irreversible actions (deleting files, sending messages/emails, payments, passwords).
- Press **`F9`** to mute or **`Esc` twice** to stop playback instantly at any time.

## License

MIT
