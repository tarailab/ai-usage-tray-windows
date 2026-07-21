# AI Usage Tray for Windows

[![Build](https://github.com/tarailab/ai-usage-tray-windows/actions/workflows/build.yml/badge.svg)](https://github.com/tarailab/ai-usage-tray-windows/actions/workflows/build.yml)
[![Latest release](https://img.shields.io/github/v/release/tarailab/ai-usage-tray-windows)](https://github.com/tarailab/ai-usage-tray-windows/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
[![Windows 11](https://img.shields.io/badge/Windows-11-0078D4)](https://www.microsoft.com/windows/windows-11)

See your Claude and Codex limits directly beside the Windows clock. No terminal,
API key, browser login, cookie access, telemetry, or background web requests.

![AI Usage Tray for Windows: Claude and Codex usage overlays beside the Windows clock](docs/images/social-preview.png)

## Install — about one minute

1. **[Download AIUsageTray-win-x64.exe](https://github.com/tarailab/ai-usage-tray-windows/releases/latest/download/AIUsageTray-win-x64.exe)**.
2. Double-click the downloaded file.
3. Choose **Yes** when it asks to install.
4. Look for two square percentage icons beside the Windows clock.

To update later, download the newest release and double-click it. The installer safely
closes and replaces the running copy, starts the new version, and preserves your
**Start with Windows** choice.

No administrator permission is needed. If Windows SmartScreen appears, choose
**More info → Run anyway**. Releases are currently unsigned; the source and SHA-256
checksum are public so the download can be verified.

### Why Windows shows “protected your PC”

This is the first small public project published by an independent developer under
Tarailab. SmartScreen's **unrecognized app** screen is a reputation warning for a new,
unsigned file; it is not a Microsoft Defender antivirus detection or a finding that this
release contains malware. Please only continue after confirming that the download came
from this project's GitHub Release and that its SHA-256 matches. If you prefer not to
run unsigned software, waiting for a signed release is the right choice—thank you for
checking first.

See [release verification](docs/RELEASE-VERIFICATION.md) for the exact released-file
hash, build evidence, local Defender scan result, and the status of the public
VirusTotal report.

Windows may initially place new icons behind the **^** arrow. Drag both icons beside
the clock, or enable them in **Settings → Personalization → Taskbar → Other system
tray icons**.

## What you get

![Two square percentage tray icons](docs/images/tray-icons.png)

- Two brand-colored tray percentages by default: Claude terracotta and Codex teal;
  choose Claude only, Codex only, or both.
- A perimeter bar that fills clockwise from 12 o'clock.
- Claude session, weekly, Fable availability, remaining capacity, and reset estimate in terracotta.
- Codex account window, remaining capacity, exact reported reset, and local token activity in teal.
- Hover cards that stay separated: Codex above Claude.
- `Ctrl+Alt+C` for Claude and `Ctrl+Alt+O` for Codex overlays.
- Automatic 30-second local refresh and silent Windows startup.
- One-click GitHub help and uninstall from either tray menu.

## What appears on different setups

Both icons are visible by default so a newly installed provider can activate automatically.
If only one matters to you, right-click either icon and use **Tray icons** to choose
**Claude only**, **Codex only**, or **Both**. There is no zero-icon option, so settings
and Exit cannot become unreachable.

| What is on this PC | Claude icon | Codex icon |
|---|---|---|
| Both have local usage data | Percentage | Percentage |
| Only Claude has data | Percentage | Gray `–` and “Codex not detected (optional)” |
| Only Codex has data | Gray `–` and Claude guidance | Percentage |
| Neither has data | Two gray `–` icons plus a one-time setup explanation |
| Data exists but cannot be read | `!` with repair guidance | `!` with repair guidance |
| Data is old | Last percentage with a gray perimeter and “Stale” in the card | Same |

Claude Code by itself does not currently expose the safe local percentage history this
tool needs. If Claude Code is detected without Claude Desktop, the Claude card explains
that limitation; Codex monitoring continues normally. The app never reuses a Claude login
token to work around it.

![Claude usage overlay](docs/images/claude-overlay.png)

![Codex usage overlay](docs/images/codex-overlay.png)

## Privacy by design

AI Usage Tray is intentionally less invasive than monitors that reuse login tokens.

| It does | It does not |
|---|---|
| Read Claude Desktop's local percentage history | Read or decrypt OAuth tokens, cookies, or API keys |
| Scan recent local Codex session logs for `token_count` records | Send prompts, filenames, account data, or usage anywhere |
| Store reset and icon-visibility preferences on your PC | Include analytics, advertising, telemetry, or an update service |
| Open GitHub only when you click `@tarailab` | Make automatic network requests |

The Codex reader scans the tail of recent local session files to find the newest
structured `token_count` event. Other event contents are not parsed or stored.
See [SECURITY.md](SECURITY.md) for the full boundary and the dated
[release security review](docs/SECURITY-REVIEW.md) for checks and residual risks.

## Files and path detection

- App: `%LOCALAPPDATA%\Programs\AIUsageTray\AIUsageTray.exe`
- Settings: `%LOCALAPPDATA%\AIUsageTray\settings.json`
- Startup: the current user's Windows `Run` entry; no service, scheduled task, or admin rights
- Claude: the newest supported Claude Desktop history in Roaming AppData or its Windows app package
- Codex: `%CODEX_HOME%\sessions` when `CODEX_HOME` is configured, otherwise `%USERPROFILE%\.codex\sessions`

`CODEX_HOME` is read from the process, user, and machine environment in that order.
An explicitly configured but missing directory is shown as a configuration error instead
of silently reading the wrong account. Portable mode uses the same provider detection;
settings are still stored in Local AppData if you change them. This follows the
[official Codex state-directory behavior](https://developers.openai.com/codex/codex-manual.md).

## Understanding the numbers

The large number is **percentage used**, not percentage remaining. Green is normal,
amber begins at 65%, and red begins at 85%.

Claude Desktop currently does not save the separate Fable percentage in its local
history on every build. When unavailable, the row says so instead of guessing.
Claude reset timestamps are inferred from locally observed resets. If your weekly
reset has not been learned, right-click the Claude icon and choose **Weekly reset
fallback…** to enter the day and time shown by Claude. Known resets show both a
countdown and the local reset time; clock text follows your Windows 12/24-hour setting.

Codex account limits and reset timestamps come from its newest local rate-limit
event. “Task tokens” is activity in the latest task, not remaining context capacity.
Both file formats are owned by their respective vendors and can change; stale or
unrecognized data is shown explicitly.

## Controls

| Action | Claude | Codex |
|---|---|---|
| Hover icon | Bottom usage card | Card above Claude |
| Double-click | Toggle overlay | Toggle overlay |
| Global shortcut | `Ctrl+Alt+C` | `Ctrl+Alt+O` |
| Right-click | Settings and actions | Settings and actions |

The shared right-click actions are **Tray icons**, **Start with Windows**, **Help and
documentation**, **Uninstall**, and **Exit AI Usage Tray**. Changes made from either
provider menu are reflected in the other.

Press `Esc` or click **×** to close an overlay. The `@tarailab` handle opens this
repository only when clicked. Choose **Detection details…** to see the exact state,
data folder, source file, last check, and non-sensitive technical error if there is one.
Choose **Help and documentation · GitHub** to open the project guide and troubleshooting.

## Uninstall

Right-click either tray icon, choose **Uninstall…**, then choose whether to keep the
small settings file. Both icons and the Windows startup entry are removed together.

## Troubleshooting

Start with [the beginner-friendly troubleshooting guide](docs/TROUBLESHOOTING.md).
When reporting a problem, please use the GitHub bug form; it explains exactly which
non-sensitive details are helpful.

## Build from source

Requirements: Windows 11 and the .NET 8 SDK.

```powershell
dotnet run --project tests/AIUsageTray.Tests/AIUsageTray.Tests.csproj -c Release
./scripts/build-release.ps1
```

The release script runs sanitized fixture tests and creates a self-contained,
single-file Windows executable plus its SHA-256 checksum under `artifacts/release`.

## Project status

This is an independent community project by [@tarailab](https://github.com/tarailab),
created by Mindaugas. It is not affiliated with or endorsed by Anthropic or OpenAI.
Claude and Codex are trademarks of their respective owners.

Contributions are welcome under the [MIT license](LICENSE). Please read
[CONTRIBUTING.md](CONTRIBUTING.md) before opening a pull request.
