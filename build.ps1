param(
    [string]$Version
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = dotnet msbuild ClassPulse\ClassPulse.csproj -getProperty:Version
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($Version)) {
        throw "Could not read Version from ClassPulse\ClassPulse.csproj."
    }
}

$Version = $Version.Trim()
if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$') {
    throw "Invalid version '$Version'. Expected SemVer format X.Y.Z (optional prerelease suffix)."
}

$commit = git rev-parse --short HEAD
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($commit)) {
    throw "Could not read the commit hash."
}
$commit = $commit.Trim()

dotnet publish ClassPulse\ClassPulse.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:UseAppHost=true "-p:Version=$Version"
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

iscc.exe "/DMyAppVersion=$Version" "/DMyAppCommit=$commit" ClassPulseSetup.iss
if ($LASTEXITCODE -ne 0) {
    throw "iscc.exe failed with exit code $LASTEXITCODE."
}
