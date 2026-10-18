$ErrorActionPreference = 'Stop'
$repo = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
Push-Location $repo
try {
 $progress = Get-Content iterations/progress.json -Raw | ConvertFrom-Json
 if ($progress.completed -ne 150) { throw 'All 150 implementation passes must precede finalization.' }
 & ./tools/development/checkpoint.ps1 -Number 150
 if ($LASTEXITCODE -ne 0) { throw 'Final checkpoint did not pass.' }
 python tools/development/audit.py
 if ($LASTEXITCODE -ne 0) { throw 'Iteration audit did not pass.' }
 python tools/development/evidence.py
 if ($LASTEXITCODE -ne 0) { throw 'Evidence generation failed.' }
 Write-Output 'Final acceptance is complete. Review and commit evidence before the authorized main push.'
} finally { Pop-Location }
