#Requires -Version 7.0
param([switch]$Instrument)
$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$run = Join-Path $repo ('build/fuzz/' + [Guid]::NewGuid().ToString('N'))
function RunDotnet([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit code $LASTEXITCODE" }
}
RunDotnet @('build', (Join-Path $PSScriptRoot 'DocForge.Fuzz.csproj'), '-c', 'Release', '--disable-build-servers', "-p:BuildRoot=$run")
$binary = Join-Path $run 'bin/DocForge.Fuzz/Release/net10.0'
$seeds = @(Get-ChildItem (Join-Path $PSScriptRoot 'seeds/cli') -File | Sort-Object Name | ForEach-Object FullName)
# Replay before instrumentation, without a fuzzer's shared-memory environment.
RunDotnet (@((Join-Path $binary 'DocForge.Fuzz.dll'), '--replay') + $seeds)
if ($Instrument) {
    $toolDir = Join-Path $run 'instrumenter'
    RunDotnet @('tool', 'install', 'SharpFuzz.CommandLine', '--version', '2.3.0', '--tool-path', $toolDir)
    $tool = Join-Path $toolDir $(if ($IsWindows) { 'sharpfuzz.exe' } else { 'sharpfuzz' })
    & $tool (Join-Path $binary 'DocForge.Core.dll')
    if ($LASTEXITCODE -ne 0) { throw "Instrumentation failed with exit code $LASTEXITCODE" }
}
Write-Output "Fuzz binary directory: $binary"
Write-Output "Instrumented: $($Instrument.IsPresent)"
