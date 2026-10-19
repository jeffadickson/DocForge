$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
Push-Location $repo
try {
 & ./tools/development/coverage-checkpoint.ps1 -Number 150
 if($LASTEXITCODE -ne 0){throw 'Final coverage checkpoint failed.'}
 python tools/development/coverage_audit.py
 if($LASTEXITCODE -ne 0){throw 'Coverage run audit failed.'}
 python tools/development/coverage_requirements.py
 if($LASTEXITCODE -ne 0){throw 'Requirement evidence failed.'}
 python tools/development/coverage_summary.py
 if($LASTEXITCODE -ne 0){throw 'Coverage summary failed.'}
 python tools/development/coverage_package_receipt.py
 if($LASTEXITCODE -ne 0){throw 'Package receipt failed.'}
 Write-Output 'Final evidence is ready for the authorized main commit and push.'
}finally{Pop-Location}
