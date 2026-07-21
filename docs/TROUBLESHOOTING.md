# Troubleshooting

## I cannot see the icons

Click the **^** arrow beside the Windows clock. If the icons are there, drag them
onto the taskbar. You can also open **Settings → Personalization → Taskbar → Other
system tray icons** and enable AI Usage Tray.

If one provider icon is visible, right-click it and open **Tray icons**, then choose
**Claude only**, **Codex only**, or **Both**. The menu has no option to hide both.

## An icon shows a gray `–`

This is a normal optional/not-ready state. Right-click the icon to see which case
was detected:

- **Not detected:** that provider is optional; the other icon still works.
- **Waiting:** open the detected app and use it once.
- **Claude Code detected — no percentage cache:** open Claude Desktop and its Usage
  screen. The monitor intentionally does not reuse Claude Code login credentials.

Then right-click either usage icon and choose **Refresh now**.

## An icon shows `!`

This is reserved for a real read or configuration error. Hover over the icon or
right-click it to see the exact status. Common causes are a `CODEX_HOME` value that
points to a missing directory or a vendor update that changed a local file format.
Refresh once; if the message remains, report it using the GitHub bug form without
attaching private session logs.

## Codex uses a custom folder

The monitor follows `CODEX_HOME` from the process, user, or machine environment,
then reads its `sessions` subfolder. If `CODEX_HOME` is not configured, it uses
`%USERPROFILE%\.codex\sessions`. Restart AI Usage Tray after changing an environment
variable so the new value is inherited and detected.

## Fable says “not available locally”

This is expected with Claude Desktop versions that do not save the separate Fable
percentage in local history. AI Usage Tray does not access login credentials to
work around that limitation.

## A weekly reset says “learning”

The app has not observed enough local history to infer it. Open Claude's Usage
screen, note the weekly reset day and time, then right-click the Claude tray icon
and choose **Weekly reset fallback…**.

## A shortcut does nothing

Another app may already own that global shortcut. Double-click the relevant tray
icon instead. Close or reconfigure the conflicting application if you want to use
`Ctrl+Alt+C` or `Ctrl+Alt+O`.

## The values seem old

The bottom line of each card shows the data age and last local check. The monitor
checks every 30 seconds, but Claude Desktop often writes its source cache only every
few minutes. Codex writes new rate-limit data during task activity.

## Windows SmartScreen blocks the download

The initial releases are not code-signed. Confirm that the file came from the
official [tarailab GitHub releases](https://github.com/tarailab/ai-usage-tray-windows/releases),
optionally verify its SHA-256 file, then choose **More info → Run anyway**.

## How do I remove it?

Right-click either icon and choose **Uninstall…**. The dialog lets you remove or
retain the small settings file. No administrator permission is required.

## Reporting a bug safely

Use the repository's bug form. Never upload real Claude or Codex session logs;
they can contain private conversation content. Screenshots should hide any unrelated
taskbar notifications or personal information.
