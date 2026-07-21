# Release verification

This page records evidence for the exact file distributed from GitHub. It is designed
to help a cautious Windows user distinguish a new-publisher SmartScreen warning from a
malware detection.

## v0.1.0

| Item | Value |
|---|---|
| Release asset | [`AIUsageTray-win-x64.exe`](https://github.com/tarailab/ai-usage-tray-windows/releases/download/v0.1.0/AIUsageTray-win-x64.exe) |
| SHA-256 | `e41cbc2290fc40325a16dfb4a20dfc87ccc6446f1d21adef16a86347f34d73fc` |
| Published checksum | [`AIUsageTray-win-x64.exe.sha256`](https://github.com/tarailab/ai-usage-tray-windows/releases/download/v0.1.0/AIUsageTray-win-x64.exe.sha256) |
| Release tag source | [`v0.1.0`](https://github.com/tarailab/ai-usage-tray-windows/tree/v0.1.0) |
| Automated release build | [GitHub Actions run](https://github.com/tarailab/ai-usage-tray-windows/actions/runs/29874671216) |

On 2026-07-22, the file downloaded from the public GitHub Release matched the published
SHA-256 exactly. A local Microsoft Defender custom scan of that same verified file
completed without a threat report.

## SmartScreen versus Microsoft Defender antivirus

The purple **Windows protected your PC** screen shown for v0.1.0 is SmartScreen's
reputation warning. SmartScreen uses publisher and file-hash reputation, so a first,
unsigned release from a new independent publisher starts with no reputation. It is not
the same as a Microsoft Defender antivirus alert.

The project is an open-source MIT-licensed utility. Its source, build scripts, test
fixtures, release workflow, security review, and checksum are public. The code and
security boundary received a thorough AI-assisted review with GPT-5.6 SOL, plus the
automated and local checks recorded in [SECURITY-REVIEW.md](SECURITY-REVIEW.md). This
is useful evidence, but not a claim of an independent security audit or a guarantee.

Please download only from the GitHub Release, verify the hash if you can, and do not
run a file whose hash differs. If you do not wish to run unsigned software, wait for a
signed release. Thank you for checking before you run a new project.

## VirusTotal public report

**Status: pending public report.** The verified public v0.1.0 asset is approved for a
public VirusTotal submission. A report will be linked here only after VirusTotal shows
the report for the exact SHA-256 above; this project will not claim a clean result before
that evidence exists.

VirusTotal is a multi-engine malware-scanning opinion, not a guarantee of safety, and a
public submission is shared with the security community. That is appropriate for this
already-public release binary. A successful VirusTotal scan does not remove SmartScreen;
publisher signing and reputation are separate Windows signals.
