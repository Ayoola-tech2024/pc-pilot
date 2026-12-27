# Security Policy

## Local-First Key Storage

- PC Pilot **never** uploads, logs, or commits your `GEMINI_API_KEY`.
- `PC-Pilot-Setup.exe` and `setup.ps1` save keys outside the repository at `%USERPROFILE%\.config\pc-pilot\env` with **user-only NTFS ACL permissions** (inherited rules stripped).
- If you ever suspect a key was pasted into a chat, screenshot, or log, **rotate it immediately** in [Google AI Studio](https://aistudio.google.com/apikey).

## Built-In Safety Guardrails

- **No blind `Alt+F4` or `2xEsc` tool execution** — closing apps uses surgical `WM_CLOSE` via `close_window` (which refuses ambiguous multi-window matches), and exiting PC Pilot uses `quit_self`.
- **HUD capture exclusion** — overlay forms use `WDA_EXCLUDEFROMCAPTURE` so private HUD states don't pollute vision calls.
- **Instant user override** — clickable **Mute** / **Stop** pill buttons, `F9` mute, and double-`Esc` audio stop work globally at any time.
- **Spoken confirmation** — PC Pilot is instructed to ask before destructive/irreversible actions (deleting files, sending messages/emails, payments, passwords, locking PC).

## Reporting a Vulnerability

Please report security issues privately by opening a GitHub Security Advisory on this repository (do **not** post live API keys or exploit details in public issues).
