# Contributing

Thanks for helping make usage visibility better on Windows.

## Before opening a change

1. Search existing issues.
2. Keep the app local-only: no credential extraction, automatic network calls,
   telemetry, advertising, or background updater.
3. Never commit real Claude or Codex files. Add the smallest sanitized fixture.
4. Preserve the beginner experience: one download, no administrator rights, and
   plain-language errors.

## Development

Use Windows 11 and the .NET 8 SDK.

```powershell
dotnet restore AIUsageTray.sln
dotnet build AIUsageTray.sln -c Release --no-restore
dotnet run --project tests/AIUsageTray.Tests/AIUsageTray.Tests.csproj -c Release
```

For UI changes, regenerate documentation images with `--render-docs` and inspect
all three PNGs before committing.

Pull requests should explain the user-visible change, privacy impact, and checks
run. Small, focused changes are easiest to review.
