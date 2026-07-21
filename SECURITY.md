# Security and privacy

## Data boundary

AI Usage Tray runs entirely on the current Windows account. It makes no automatic
network requests and contains no telemetry or update service.

It reads:

- Claude Desktop's local `plan-usage-history.json`, which contains sampled plan
  percentages and timestamps.
- The tail of up to 12 recently modified Codex `.jsonl` session files, solely to
  locate and parse the newest structured `token_count` event.
- Its own `%LOCALAPPDATA%\AIUsageTray\settings.json` reset and icon-visibility preferences.

It does not intentionally parse, save, display, or transmit prompts, tool results,
filenames, credentials, cookies, OAuth tokens, or API keys. No usage data leaves
the computer. Clicking `@tarailab` or the GitHub menu item is the only action that
opens a network destination.

## Defensive parsing

Vendor files are treated as untrusted local input even though they normally come
from Claude or Codex:

- Claude history is limited to 32 MB, 50,000 samples, a shallow JSON structure,
  recognized percentage keys, and a short organization identifier.
- Codex scanning considers only the 12 newest `.jsonl` files, reads at most 32 MB
  from each tail, rejects candidate lines over 1 MB, caps directory enumeration,
  skips filesystem reparse points, and parses only structured `token_count` fields.
- Settings are limited to 64 KB and replaced atomically from a new same-directory
  file so an interrupted write cannot leave a partially written configuration.

Malformed, oversized, inaccessible, or changed formats produce a local status
message; they do not trigger a network fallback or credential access.

## Local permissions

Installation is per-user and does not request administrator rights. The executable
is copied to `%LOCALAPPDATA%\Programs\AIUsageTray`, and startup uses the current
user's standard `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` entry.

Installer and uninstall targets are resolved and checked beneath the current
account's Local AppData directory. Process arguments are passed separately rather
than composed into a shell command, and the startup entry is accepted only when it
exactly matches the installed executable.

## Release supply chain

- There are no application `PackageReference` dependencies; the self-contained
  build uses the .NET 8 runtime supplied by the pinned SDK.
- GitHub Actions are pinned to full commit SHAs and run with minimum repository
  permissions and checkout credentials disabled.
- Build and release workflows verify formatting and query NuGet's current
  vulnerability advisory feed.
- Every release includes a SHA-256 checksum. Releases are currently unsigned, so
  Windows SmartScreen reputation is a known distribution limitation, not a claim
  of code signing.
- Exact release-file verification evidence, including the public SHA-256 and the
  current VirusTotal-report status, is kept in
  [docs/RELEASE-VERIFICATION.md](docs/RELEASE-VERIFICATION.md).

## Trust boundary and limitations

This utility does not defend against another process already running as the same
Windows user. Such a process can read the same vendor files, replace per-user
executables, alter environment variables, or modify HKCU startup entries. A
compromised Windows account is outside this app's security boundary.

Claude and Codex own their local file formats and may change them without notice.
The parser fails closed with an unavailable/error state when it cannot safely
recognize the expected data. This project is independently reviewed and tested,
but has not received a paid third-party penetration test.

The dated initial-release evidence and remediated findings are recorded in
[docs/SECURITY-REVIEW.md](docs/SECURITY-REVIEW.md). The review included a thorough
AI-assisted source and security-boundary review with GPT-5.6 SOL, alongside the
automated checks listed there. It is not a substitute for an independent penetration
test or a guarantee of security.

## Reporting a vulnerability

Please do not open a public issue for a vulnerability involving possible data
exposure. Use GitHub's **Security → Report a vulnerability** function in this
repository. Include reproduction steps and the affected version, but never attach
real Claude or Codex session logs. Sanitized minimal samples are welcome.

Security reports will be acknowledged as soon as practical. This volunteer project
does not promise a formal response SLA.
