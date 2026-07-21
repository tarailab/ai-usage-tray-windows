# Release security review — 2026-07-21

This is a maintainer-led source, build, dependency, and local-runtime review for
the initial Windows release. It included a thorough AI-assisted source and
security-boundary review with GPT-5.6 SOL. It is not a paid third-party penetration
test, an independent audit, or a warranty.

## Release decision

**Code and privacy boundary: go. Distribution reputation: conditional go.**

The reviewed app has no known critical, high, or medium code vulnerability left
open. It is local-only, has no application package dependencies, and the release
artifact passed the checks below. The executable is not yet Authenticode-signed;
that remains the primary trust and SmartScreen limitation before broad promotion.

## Scope reviewed

- Claude and Codex local-file discovery and parsing
- Settings migration, parsing, persistence, and tray visibility recovery
- Install, in-place update, HKCU startup, help links, and uninstall
- Process launches, command arguments, global hotkeys, overlays, and error paths
- Network, credential, telemetry, IPC, WMI, and native-call surface
- Git history, repository files, NuGet advisories, .NET analyzers, and workflows
- Self-contained release executable and checksum

## Findings and disposition

| Finding | Risk | Disposition |
|---|---:|---|
| Vendor files could consume excessive memory or directory traversal time | Medium local availability | Fixed with size, depth, count, line, tail, and enumeration bounds; reparse points skipped |
| Settings writes could be interrupted mid-file | Low reliability | Fixed with bounded reads and atomic same-directory replacement |
| Workflow actions used mutable major-version tags | Medium supply chain | Fixed by pinning verified official-action commits to full SHAs |
| Startup detection accepted any value containing the executable name | Low integrity/diagnostics | Fixed with exact command matching |
| Explorer and uninstall arguments were manually quoted strings | Low robustness | Fixed with separated process arguments, managed-path validation, and batch marker escaping |
| Unexpected refresh or menu errors could terminate the UI thread | Low availability | Fixed with contained errors and one-time local notification |
| Release executable has no Authenticode signature | Medium reputation/distribution | Open and prominently disclosed; checksum is provided |
| No independent penetration test | Informational | Open and disclosed |

## Verification evidence

- .NET analyzers at `latest-recommended`: no source warnings
- NuGet live advisory query: no vulnerable direct or transitive packages
- Gitleaks current tree and complete patch history: no leaks
- Source API sweep: no network client, credential, telemetry, IPC, or WMI APIs
- Sanitized/adversarial tests: oversized, malformed, unknown, and custom-path data;
  settings migration and no-zero-icon recovery; bounded display strings
- Microsoft Defender: no threats with real-time protection enabled and signatures
  updated 2026-07-21
- Release build and SHA-256 generation: passed

## Remaining trust boundary

Another process already running as the same Windows user can modify the same
vendor files, environment variables, HKCU values, and per-user executable. That is
outside this utility's boundary. Claude and Codex may also change their private
local formats; unrecognized input fails closed as unavailable/error.

See the ongoing disclosure and reporting policy in [SECURITY.md](../SECURITY.md).
