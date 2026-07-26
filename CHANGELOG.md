# Changelog

All notable changes are documented here. This project follows semantic versioning.

## 0.1.1 — 2026-07-26

- Fixed Codex monitoring when an older or incomplete local `token_count` event has
  `null` nested data. Valid newer usage events now continue to be read normally.

## Unreleased

- Added a GitHub-ready social preview, visual landing section, and public launch kit.
- Clarified the project publisher and individual maker in the README.

## 0.1.0 — 2026-07-21

- Initial public release.
- Claude and Codex percentages in two Windows tray icons owned by one process.
- Clockwise square perimeter usage indicators with large numbers.
- Separate hover cards and global keyboard overlays.
- Local-only, credential-free data readers with 30-second refresh.
- Optional per-user Claude weekly reset fallback.
- Per-user installation, silent startup, and one-click uninstall.
- Explicit ready, stale, waiting, not-detected, and error states.
- Calm gray optional icons for one-provider and no-provider setups.
- One-time guidance when neither provider has local usage data.
- Official `CODEX_HOME` resolution before the default `.codex` path.
- Detected-path details in menus and source-folder actions.
- Safe replacement of a running installed copy during updates.
- Claude labels matching its Usage screen, with relative reset countdowns and system-formatted local times.
- Both tray icons visible by default with per-provider visibility controls in either tray menu.
- GitHub help entry plus bounded local-file parsing and release-workflow hardening.
- A mutually exclusive Claude-only, Codex-only, or Both tray-icon selector.
- Updates preserve the user's Start with Windows choice; both tray menus refresh their shared state when opened.
- Distinct high-contrast terracotta Claude and teal Codex tray-icon backgrounds.
- Matching terracotta Claude and teal Codex usage bars in hover cards and overlays.
