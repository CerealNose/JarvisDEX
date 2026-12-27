[CmdletBinding()]
param(
    [string] $PlatformJar = "$env:ANDROID_HOME\platforms\android-35\android.jar",
    [string] $D8 = "$env:ANDROID_HOME\build-tools\35.0.0\d8.bat"
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (!(Test-Path $PlatformJar) -or !(Test-Path $D8)) {
    throw 'Install Android SDK platform 35 and build-tools 35.0.0 or pass -PlatformJar and -D8.'
}
$PlatformJar = (Resolve-Path $PlatformJar).Path
$D8 = (Resolve-Path $D8).Path
Push-Location $PSScriptRoot
try {
    $stage = Join-Path $PSScriptRoot ("build\" + [guid]::NewGuid().ToString("N"))
    $out = Join-Path $stage "JarvisDEX"
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    javac --release 8 -cp $PlatformJar -d $stage android/JarvisIcons.java
    if ($LASTEXITCODE) { throw 'javac failed' }
    & $D8 --min-api 28 --lib $PlatformJar --output "$out\icons.jar" "$stage\JarvisIcons.class"
    if ($LASTEXITCODE) { throw 'D8 failed' }
    dotnet publish src/JarvisDEX.csproj -c Release --no-self-contained -o $out --nologo
    if ($LASTEXITCODE) { throw 'dotnet publish failed' }
    Copy-Item assets/Dusk.jpg, Guide.txt, docs/QRCoder.txt, docs/ZXing.txt -Destination $out
    $zip = Join-Path $PSScriptRoot 'build\JarvisDEX-win-x64.zip'
    Compress-Archive -LiteralPath $out -DestinationPath $zip -Force
    Get-FileHash $zip -Algorithm SHA256
} finally {
    Pop-Location
}
