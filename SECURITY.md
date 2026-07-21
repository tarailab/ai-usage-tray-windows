# Security and privacy

## Data boundary

AI Usage Tray runs entirely on the current Windows account. It makes no automatic
network requests and contains no telemetry or update service.

It reads:

- Claude Desktop's local `plan-usage-history.json`, which contains sampled plan
  percentages and timestamps.
- The tail of up to 12 recently modified Codex `.jsonl` session files, solely to
  locate and parse the newest structured `token_count` event.
- Its own optional `%LOCALAPPDATA%\AIUsageTray\settings.json` reset fallback.

It does not intentionally parse, save, display, or transmit prompts, tool results,
filenames, credentials, cookies, OAuth tokens, or API keys. No usage data leaves
the computer. Clicking `@tarailab` or the GitHub menu item is the only action that
opens a network destination.

## Local permissions

Installation is per-user and does not request administrator rights. The executable
is copied to `%LOCALAPPDATA%\Programs\AIUsageTray`, and startup uses the current
user's standard `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` entry.

## Reporting a vulnerability

Please do not open a public issue for a vulnerability involving possible data
exposure. Use GitHub's **Security → Report a vulnerability** function in this
repository. Include reproduction steps and the affected version, but never attach
real Claude or Codex session logs. Sanitized minimal samples are welcome.

Security reports will be acknowledged as soon as practical. This volunteer project
does not promise a formal response SLA.
