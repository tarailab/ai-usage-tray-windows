# Launch kit

This is a small, local-only utility. The best launch tone is practical and transparent:
show the problem it solves, state the local-data boundary plainly, and ask for
compatibility feedback rather than stars.

## Identity

Use **Tarailab** as the project and publisher name. Use a human byline in posts:

> I am Mindaugas, building small AI tools under Tarailab.

That gives the project a recognizable home while making it clear that there is a real
maker available to answer questions. Do not create a faceless company voice or an
anonymous throwaway account.

## Links to use

- Repository: <https://github.com/tarailab/ai-usage-tray-windows>
- Windows download: <https://github.com/tarailab/ai-usage-tray-windows/releases/latest>
- Security boundary: <https://github.com/tarailab/ai-usage-tray-windows/blob/main/SECURITY.md>
- Bug report: <https://github.com/tarailab/ai-usage-tray-windows/issues/new/choose>

## Communities

There is no established, high-signal Windows-only community for both tools. Use the
product communities below and make the Windows focus explicit in the title.

| Community | Exact link | Best use |
|---|---|---|
| ClaudeAI on Reddit | <https://www.reddit.com/r/ClaudeAI/> | First showcase and Claude usage feedback |
| Claude Code on Reddit | <https://www.reddit.com/r/ClaudeCode/> | Claude Code-specific detection questions |
| Codex on Reddit | <https://www.reddit.com/r/codex/> | Codex Windows and local-session compatibility |
| OpenAI Developer Community: Codex | <https://community.openai.com/c/codex/37> | Technical feedback from Codex users |
| Hacker News: Show HN | <https://news.ycombinator.com/showhn.html> | Later launch after real-user feedback |

## First post: r/ClaudeAI

Post at <https://www.reddit.com/r/ClaudeAI/> as a project showcase. Before submitting,
read the community's current rules and use its showcase flair if it is available.

**Title**

```text
[Showcase] I built AI Usage Tray for Windows — Claude + Codex limits beside the clock
```

**Body**

```text
I am Mindaugas, building small AI tools under Tarailab. I made AI Usage Tray because I
kept losing track of session and weekly limits while moving between Claude Code and
Codex on Windows.

It adds configurable Claude and Codex tray icons plus keyboard overlays. It shows
percentage used, remaining capacity, reset times, and the latest local task activity.
It reads only existing local usage files: no API key, browser login, credential reuse,
telemetry, or background web requests.

It is free and open source. Windows installer, source, SHA-256 checksum, and the
security boundary are here:
https://github.com/tarailab/ai-usage-tray-windows/releases/latest

Important limitation: Claude Code alone does not expose the local percentage history
needed for Claude's percent display, so the Claude panel needs Claude Desktop's Usage
data. Codex monitoring works independently from its local session events.

I would value feedback from Windows users running only Claude, only Codex, or both—
especially whether detection and reset times match what you see.
```

## Second post: OpenAI Developer Community / Codex

Post at <https://community.openai.com/c/codex/37>. Frame it as a compatibility request,
not an advertisement.

**Title**

```text
Windows local Codex usage tray monitor — looking for compatibility feedback
```

**Body**

```text
I am Mindaugas, building under Tarailab. I made a free, open-source Windows tray utility
that reads Codex's newest local token_count/rate-limit event and shows the account
window, reset time, remaining capacity, and latest task tokens beside the clock.

It never reads credentials and makes no network requests. It can also optionally show
Claude Desktop usage, but Codex works independently.

Download/source/security boundary:
https://github.com/tarailab/ai-usage-tray-windows/releases/latest

I am looking for compatibility feedback across current Codex CLI/Desktop setups,
CODEX_HOME configurations, and plan types. Does the displayed account window and reset
time match the latest Codex UI on your Windows machine?
```

## Later: Hacker News

Use <https://news.ycombinator.com/showhn.html> only after a few real users have tried
the utility and you can be present to answer technical questions. It is not a good
first destination for a brand-new account.

**Title**

```text
Show HN: AI Usage Tray – Claude and Codex usage beside the Windows clock
```

Keep the opening short, personal, and factual. Link to the GitHub release, explain the
local-only boundary, and do not ask for stars, upvotes, or comments.

## After posting

1. Reply to every genuine question in the first day.
2. Treat detection failures as issues, not debates: ask for the non-sensitive diagnostic
   details documented in the bug form.
3. Do not repost the same launch repeatedly. Ship a concrete improvement before a later
   update.
4. Acknowledge that the first release is unsigned; point users to the public checksum
   and source instead of minimizing it.
