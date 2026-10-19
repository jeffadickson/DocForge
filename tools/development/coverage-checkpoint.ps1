param([Parameter(Mandatory=$true)][ValidateSet(50,100,150)][int]$Number)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
Push-Location $repo
try {
 $progress=Get-Content iterations/runs/coverage-20261018/progress.json -Raw | ConvertFrom-Json
 if($progress.completed -ne $Number){throw 'Only the current scheduled checkpoint can run tests.'}
 $dirty=git status --porcelain -- src tests tools .config DocForge.slnx Directory.Build.props global.json
 if($dirty){throw 'Commit the current ten-iteration source batch before checkpoint execution.'}
 $revision=(git rev-parse HEAD).Trim()
 $artifact=Join-Path $repo ('build/coverage-run/{0:000}/{1}' -f $Number,[guid]::NewGuid().ToString('N'))
 New-Item -ItemType Directory -Path $artifact -Force | Out-Null
 $env:DOCFORGE_TEST_ROOT=$repo;$env:DOCFORGE_CHECKPOINT="$Number"
 dotnet build DocForge.slnx -c Release --nologo
 if($LASTEXITCODE -ne 0){throw 'Checkpoint build failed.'}
 dotnet test tests/DocForge.NUnit/DocForge.NUnit.csproj -c Release --no-build --no-restore --settings tools/development/coverage.runsettings --collect 'XPlat Code Coverage' --logger 'trx;LogFileName=results.trx' --results-directory $artifact
 $testExit=$LASTEXITCODE
 $coverage=Get-ChildItem -LiteralPath $artifact -Recurse -Filter coverage.cobertura.xml | Select-Object -First 1
 if(!$coverage){throw 'Coverlet did not produce coverage.'}
 dotnet tool run reportgenerator "-reports:$($coverage.FullName)" "-targetdir:$artifact/html" '-reporttypes:Html;JsonSummary;TextSummary'
 if($LASTEXITCODE -ne 0){throw 'ReportGenerator failed.'}
 python tools/development/coverage_evidence.py $repo $Number $artifact $revision $testExit
 if($LASTEXITCODE -ne 0 -or $testExit -ne 0){throw 'Checkpoint failed; repair it before continuing.'}
} finally {Pop-Location}
