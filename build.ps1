<#
.SYNOPSIS
    Builds the app, runs the tests or fixes the code formatting.

.DESCRIPTION
    While it runs, the .NET and NuGet folders, the user profile and TEMP point to .cache, so nothing is
    written to the real profile. PATH and the system itself do not change.

    The .NET SDK and ffmpeg are needed for the build but are too big for the repository. If they are
    missing, the script downloads them once, about 465 MB, and verifies the checksums.

.EXAMPLE
    .\build.ps1                     # the finished app in dist\
    .\build.ps1 portable            # the same app as an archive in release\, to share
    .\build.ps1 setup               # both the archive and the installer in release\
    .\build.ps1 test                # all tests
    .\build.ps1 test RingLayout     # only tests with this word in the name
    .\build.ps1 format              # indentation and using order by .editorconfig
#>
param(
    [ValidateSet('publish', 'portable', 'setup', 'test', 'format')]
    [string]$Task = 'publish',

    [string]$Filter
)

$root = $PSScriptRoot
$cache = Join-Path $root '.cache'
$dist = Join-Path $root 'dist'
$release = Join-Path $root 'release'
$dotnet = Join-Path $root '.sdk\dotnet.exe'
$ffmpeg = Join-Path $cache 'ffmpeg.exe'

# Change the version, change the hash too. For .NET it is in releases.json, for ffmpeg on the release page.
# The ffmpeg version is also written in licenses\ffmpeg.txt: the GPL requires saying where its source is
$sdkArchive = @{
    Url       = 'https://builds.dotnet.microsoft.com/dotnet/Sdk/11.0.101/dotnet-sdk-11.0.101-win-x64.zip'
    Algorithm = 'SHA512'
    Hash      = '990af75124d50732a6a9455cef83ed6bdccb47e46a0aec558cddebcc7767efb7e2d84e1464dbf14f9343d00fbbee24ab43d3a82be0752e0736103a6be73d788f'
}
$ffmpegArchive = @{
    Url       = 'https://github.com/ShareX/FFmpeg/releases/download/v8.1.1/ffmpeg-8.1.1-win-x64.zip'
    Algorithm = 'SHA256'
    Hash      = '7cc6977bfde8f030a57a6b46483750c955edc2a0763730028de4f3687a2aeef5'
}

$environment = @{
    DOTNET_ROOT                        = "$root\.sdk"
    DOTNET_CLI_HOME                    = "$cache\home"
    NUGET_PACKAGES                     = "$cache\nuget\packages"
    NUGET_HTTP_CACHE_PATH              = "$cache\nuget\http"
    NUGET_PLUGINS_CACHE_PATH           = "$cache\nuget\plugins"
    NUGET_SCRATCH                      = "$cache\nuget\scratch"
    # NuGet asks Windows itself for the profile folder, and Windows looks at USERPROFILE
    USERPROFILE                        = "$cache\home"
    APPDATA                            = "$cache\home\AppData\Roaming"
    LOCALAPPDATA                       = "$cache\home\AppData\Local"
    TEMP                               = "$cache\tmp"
    TMP                                = "$cache\tmp"
    DOTNET_CLI_TELEMETRY_OPTOUT        = '1'
    DOTNET_NOLOGO                      = '1'
    # Otherwise the first .NET run would add to PATH and put a certificate into the Windows store
    DOTNET_ADD_GLOBAL_TOOLS_TO_PATH    = 'false'
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    MSBUILDDISABLENODEREUSE            = '1'
}

function Install-Tools {
    if (-not (Test-Path $dotnet)) {
        # The folder appears in place only when complete: a broken unpacking will not pass for a finished one
        Move-Item (Expand-Download $sdkArchive 'sdk') "$root\.sdk"
    }

    if (-not (Test-Path $ffmpeg)) {
        $folder = Expand-Download $ffmpegArchive 'ffmpeg'
        Move-Item (Get-ChildItem $folder -Recurse -Filter 'ffmpeg.exe').FullName $ffmpeg
    }
}

function Expand-Download([hashtable]$archive, [string]$name) {
    $file = "$cache\tmp\$name.zip"
    $folder = "$cache\tmp\$name"

    Write-Host "Downloading $($archive.Url)"
    & "$env:SystemRoot\System32\curl.exe" --fail --location --output $file $archive.Url
    if ($LASTEXITCODE -ne 0) { throw "Download failed: $($archive.Url)" }

    if ((Get-FileHash $file -Algorithm $archive.Algorithm).Hash -ne $archive.Hash) {
        Remove-Item $file
        throw "Wrong file, the checksum does not match: $($archive.Url)"
    }

    if (Test-Path $folder) { Remove-Item -Recurse -Force $folder }
    New-Item -ItemType Directory $folder | Out-Null
    & "$env:SystemRoot\System32\tar.exe" -x -f $file -C $folder
    if ($LASTEXITCODE -ne 0) { throw "Unpacking failed: $file" }

    Remove-Item $file

    return $folder
}

function Publish-App([string]$folder) {
    & $dotnet publish "$root\src\FileRing.csproj" --configuration Release --output $folder
    if ($LASTEXITCODE -ne 0) { return }

    # Explorer holds the loaded library: it cannot be replaced, but it can be moved aside
    $library = Join-Path $folder 'FileRing.Explorer.dll'
    if (Test-Path $library) { Move-Item $library "$cache\tmp\explorer-$(Get-Date -Format yyyyMMddHHmmss).dll" }

    & $dotnet publish "$root\explorer\FileRing.Explorer.csproj" --configuration Release --output $folder
    if ($LASTEXITCODE -ne 0) { return }

    New-Item -ItemType Directory -Force "$folder\licenses" | Out-Null
    Copy-Item $ffmpeg $folder
    Copy-Item "$root\licenses\*" "$folder\licenses"
    Copy-Item "$root\LICENSE" "$folder\licenses\FileRing.txt"
}

function Compress-App {
    # Not from dist: the owner's settings and log are there next to the app
    $clean = Join-Path $cache 'portable\FileRing'
    if (Test-Path $clean) { Remove-Item -Recurse -Force $clean }

    Publish-App $clean
    if ($LASTEXITCODE -ne 0) { return }

    New-Item -ItemType Directory -Force $release | Out-Null
    & "$env:SystemRoot\System32\tar.exe" -a -c -f "$release\FileRing-portable.zip" -C "$cache\portable" FileRing
}

function Build-Setup {
    Compress-App
    if ($LASTEXITCODE -ne 0) { return }

    $build = Join-Path $cache 'setup'
    $project = "$root\setup\FileRing.Setup.csproj"
    # Without the archive inside this is the uninstaller, it ships with the installer
    & $dotnet build $project --configuration Release --output "$build\uninstall"
    if ($LASTEXITCODE -ne 0) { return }

    & $dotnet build $project --configuration Release --output "$build\setup" `
        "-p:AppArchive=$release\FileRing-portable.zip" "-p:Uninstaller=$build\uninstall\FileRing.exe"
    if ($LASTEXITCODE -ne 0) { return }

    Copy-Item "$build\setup\FileRing.exe" "$release\FileRing-setup.exe"
}

function Test-App {
    & $dotnet build "$root\tests\FileRing.Tests.csproj"
    if ($LASTEXITCODE -ne 0) { return }

    # Office takes the profile folder from its caller and cannot save anything in a substituted one
    Restore-Environment

    $arguments = @()
    if ($Filter) { $arguments += '-method', "*$Filter*" }
    & "$cache\build\bin\FileRing.Tests\debug_win-x64\FileRing.Tests.exe" @arguments
}

function Restore-Environment {
    foreach ($name in $previous.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previous[$name])
    }
}

function Format-Code {
    & $dotnet format "$root\src\FileRing.csproj"
    & $dotnet format "$root\explorer\FileRing.Explorer.csproj"
    & $dotnet format "$root\setup\FileRing.Setup.csproj"
    & $dotnet format "$root\tests\FileRing.Tests.csproj"
}

foreach ($folder in $environment.APPDATA, $environment.LOCALAPPDATA, $environment.TEMP) {
    New-Item -ItemType Directory -Force $folder | Out-Null
}

$previous = @{}
foreach ($name in $environment.Keys) {
    $previous[$name] = [Environment]::GetEnvironmentVariable($name)
    [Environment]::SetEnvironmentVariable($name, $environment[$name])
}

try {
    Install-Tools

    switch ($Task) {
        'publish' { Publish-App $dist }
        'portable' { Compress-App }
        'setup' { Build-Setup }
        'test' { Test-App }
        'format' { Format-Code }
    }
    $result = $LASTEXITCODE
}
finally {
    Restore-Environment
}

exit $result
