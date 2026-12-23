# Release a version

Only do this when the user asks for it.

## Automated GitHub Release (recommended)

Pushing a SemVer tag (`vX.Y.Z`, or `vX.Y.Z-prerelease`) triggers `.github/workflows/release.yml` on `windows-latest`.

### Steps

1. Confirm that `main` is up to date and CI is green on the release commit.
2. Create and push an annotated SemVer tag on the release commit:

   ```powershell
   git tag -a v1.1.0 -m "Release v1.1.0"
   git push origin v1.1.0
   ```

3. The workflow runs automatically:
   - validates the tag format (`vX.Y.Z` with optional prerelease suffix) and strips the leading `v`
   - runs the full check suite (`Test-DataFiles.ps1`, `dotnet restore`, `dotnet format whitespace --verify-no-changes`, `dotnet build -c Release`, `dotnet test -c Release`)
   - runs `.\build.ps1 -Version <version>` to publish the self-contained single-file `win-x64` binary and build the Inno Setup installer
   - creates a GitHub Release with generated release notes and attaches `ClassPulse_Setup_<version>+<hash>.exe` along with its `.sha256` checksum file (marking prerelease tags as prereleases)

No manual `<Version>` bump commit in `ClassPulse/ClassPulse.csproj` is needed. Its `<Version>` stays at the development fallback `0.0.0`.

## Local build

### Requirements

- Windows
- The SDK from `global.json`
- Inno Setup, with `iscc.exe` on the `PATH`

### Steps

1. Check that the [definition of done](../../AGENTS.md#definition-of-done) passes on the commit.
2. Run `.\build.ps1` from the repository root (uses the fallback version `0.0.0` from `ClassPulse/ClassPulse.csproj`), or pass an explicit version:

   ```powershell
   .\build.ps1 -Version 1.1.0
   ```

   The script does the following:
   - uses `-Version` if provided, or reads the fallback with `dotnet msbuild ClassPulse\ClassPulse.csproj -getProperty:Version`
   - reads the short commit hash with `git rev-parse --short HEAD`
   - publishes a self-contained single-file `win-x64` build with `-p:Version=<version>`
   - runs `iscc.exe "/DMyAppVersion=<version>" "/DMyAppCommit=<hash>" ClassPulseSetup.iss`
3. The installer is created at `InstallerOutput\ClassPulse_Setup_<version>+<hash>.exe`, for example `ClassPulse_Setup_1.1.0+abc1234.exe`. This folder is ignored by Git.

## Notes

- Never change `AppId` in `ClassPulseSetup.iss`. Installers use it to recognize and update an existing installation.
- `ClassPulseSetup.iss` defines no version or commit. Compiling it without `/DMyAppVersion=<version>` and `/DMyAppCommit=<hash>` stops with an error, so use `build.ps1`.
- The hash names the last commit, so uncommitted changes are not visible in it. Build a release only from a clean working tree.
- `SourcePath` in `ClassPulseSetup.iss` contains the target framework. Update it if the target framework changes.
- Updating the app runs `DatabaseSchemaUpdater` against the user's real database at next start. Confirm that any model change is covered by [data.md](../data.md#what-reaches-existing-databases) before release.
