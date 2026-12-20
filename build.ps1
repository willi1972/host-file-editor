param(
    [switch]$RunTests
)

$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$SrcDir      = Join-Path $ProjectRoot "src"
$TestsDir    = Join-Path $ProjectRoot "tests"
$BinDir      = Join-Path $ProjectRoot "bin"
$AssetsDir   = Join-Path $ProjectRoot "assets"

$NetDir      = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$CscExe      = Join-Path $NetDir "csc.exe"
$WpfDir      = Join-Path $NetDir "WPF"

if (-not (Test-Path $CscExe)) {
    throw "C# compiler not found at $CscExe"
}

New-Item -ItemType Directory -Force -Path $BinDir, $AssetsDir | Out-Null

# 1. Verify custom multi-resolution .ico exists in assets\app.ico
$IconPath = Join-Path $AssetsDir "app.ico"
if (-not (Test-Path $IconPath)) {
    throw "Application icon not found at $IconPath"
}

# 2. Compile main native WPF executable (HostsEditor.exe) with UAC & DPI manifest
$ExePath      = Join-Path $BinDir "HostsEditor.exe"
$ManifestPath = Join-Path $SrcDir "app.manifest"

$SourceFiles = @(
    (Join-Path $SrcDir "Properties\AssemblyInfo.cs"),
    (Join-Path $SrcDir "Models\HostsEntry.cs"),
    (Join-Path $SrcDir "Models\HostsLine.cs"),
    (Join-Path $SrcDir "Services\HostsFileService.cs"),
    (Join-Path $SrcDir "Services\BackupManager.cs"),
    (Join-Path $SrcDir "Services\DnsFlushService.cs"),
    (Join-Path $SrcDir "UI\AppIcon.cs"),
    (Join-Path $SrcDir "UI\AppStyles.cs"),
    (Join-Path $SrcDir "UI\EntryDialog.cs"),
    (Join-Path $SrcDir "UI\BackupsDialog.cs"),
    (Join-Path $SrcDir "UI\MainWindow.cs"),
    (Join-Path $SrcDir "Program.cs")
)

$CscArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/out:$ExePath",
    "/win32manifest:$ManifestPath",
    "/win32icon:$IconPath",
    "/resource:$IconPath,HostsEditor.app.ico",
    "/reference:$NetDir\System.dll",
    "/reference:$NetDir\System.Core.dll",
    "/reference:$NetDir\System.Xml.dll",
    "/reference:$NetDir\System.Xaml.dll",
    "/reference:$WpfDir\WindowsBase.dll",
    "/reference:$WpfDir\PresentationCore.dll",
    "/reference:$WpfDir\PresentationFramework.dll"
) + $SourceFiles

Write-Host "Building $ExePath ..."
& $CscExe @CscArgs
if ($LASTEXITCODE -ne 0) {
    throw "Compilation of HostsEditor.exe failed with exit code $LASTEXITCODE"
}
Write-Host "Built successfully: $ExePath"

# 3. Optionally build and run automated unit test suite
if ($RunTests) {
    $TestExePath = Join-Path $BinDir "HostsEditor.Tests.exe"
    $TestSources = @(
        (Join-Path $SrcDir "Models\HostsEntry.cs"),
        (Join-Path $SrcDir "Models\HostsLine.cs"),
        (Join-Path $SrcDir "Services\HostsFileService.cs"),
        (Join-Path $SrcDir "Services\BackupManager.cs"),
        (Join-Path $SrcDir "Services\DnsFlushService.cs"),
        (Join-Path $TestsDir "HostsEditorTests.cs")
    )

    $TestArgs = @(
        "/nologo",
        "/target:exe",
        "/platform:x64",
        "/out:$TestExePath",
        "/reference:$NetDir\System.dll",
        "/reference:$NetDir\System.Core.dll"
    ) + $TestSources

    Write-Host "Building $TestExePath ..."
    & $CscExe @TestArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Compilation of HostsEditor.Tests.exe failed with exit code $LASTEXITCODE"
    }

    Write-Host ""
    & $TestExePath
    if ($LASTEXITCODE -ne 0) {
        throw "Unit tests failed with exit code $LASTEXITCODE"
    }
}
