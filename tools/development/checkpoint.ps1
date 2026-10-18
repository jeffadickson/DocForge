param([Parameter(Mandatory=$true)][ValidateSet(50,100,150)][int]$Number)
$ErrorActionPreference = 'Stop'
$repo = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
Push-Location $repo
try {
 $last = Get-Content iterations/journal.jsonl -Tail 1 | ConvertFrom-Json
 if ($last.pass -ne $Number) { throw 'Tests may run only at the current scheduled checkpoint.' }
 $revision = (git rev-parse HEAD).Trim()
 dotnet build DocForge.slnx -c Release --nologo
 if ($LASTEXITCODE -ne 0) { throw 'Checkpoint compilation failed.' }
 $report = 'iterations/checkpoints/{0:000}.json' -f $Number
 if (Test-Path -LiteralPath $report) {
  $attempt = 1
  do { $archive = 'iterations/checkpoints/{0:000}-attempt{1:000}.json' -f $Number,$attempt; $attempt++ } while (Test-Path -LiteralPath $archive)
  Copy-Item -LiteralPath $report -Destination $archive
 }
 dotnet build/bin/DocForge.Tests/Release/net10.0/DocForge.Tests.dll --root $repo --checkpoint $Number --report $report --commit $revision
 if ($LASTEXITCODE -ne 0) { throw 'Acceptance checkpoint failed. Fix the current checkpoint before continuing.' }
}
finally { Pop-Location }
