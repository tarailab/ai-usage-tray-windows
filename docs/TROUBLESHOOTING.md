# Troubleshooting

## I cannot see the icons

Click the **^** arrow beside the Windows clock. If the icons are there, drag them
onto the taskbar. You can also open **Settings → Personalization → Taskbar → Other
system tray icons** and enable AI Usage Tray.

## An icon shows `!`

Open and use the corresponding app once:

- For Claude, open Claude Desktop and confirm it is signed in.
- For Codex, start or continue any Codex task so a local usage event is written.

Then right-click either usage icon and choose **Refresh now**.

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
