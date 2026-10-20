param([string]$Filter,[ValidateRange(0,20)][int]$Iteration=0,[switch]$Coverage)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$artifact=Join-Path $repo ('build/verification/{0:000}/{1}' -f $Iteration,[guid]::NewGuid().ToString('N'))
$saved=@{}
$names=@('DOCFORGE_TEST_ROOT','DOCFORGE_CHECKPOINT','DOCFORGE_RUN_DIR','DOCFORGE_VERIFICATION','DOTNET_PROCESSOR_COUNT')
foreach($name in $names){$saved[$name]=[Environment]::GetEnvironmentVariable($name)}
Push-Location $repo
$stage='capture'
try {
 $env:DOCFORGE_TEST_ROOT=$repo;$env:DOCFORGE_CHECKPOINT='0';$env:DOCFORGE_RUN_DIR='independent';$env:DOCFORGE_VERIFICATION='1';$env:DOTNET_PROCESSOR_COUNT='2'
 python tools/development/verification.py capture $artifact
 if($LASTEXITCODE -ne 0){throw 'Source capture failed.'}
 $stage='evidence-index-tests'
 python -m unittest discover -s tools/development -p test_*.py
 if($LASTEXITCODE -ne 0){throw 'Evidence index tests failed.'}
 $stage='build'
 dotnet build DocForge.slnx -c Release --nologo --disable-build-servers -m:1
 if($LASTEXITCODE -ne 0){throw 'Verification build failed.'}
 $testArgs=@('test','tests/DocForge.NUnit/DocForge.NUnit.csproj','-c','Release','--no-build','--no-restore','--settings','tools/development/coverage.runsettings','--logger','trx;LogFileName=results.trx','--results-directory',$artifact)
 if($Filter){$testArgs+=@('--filter',$Filter)}
 if($Coverage){$testArgs+=@('--collect','XPlat Code Coverage')}
 $stage='tests'
 & dotnet @testArgs
 $testExit=$LASTEXITCODE
 $stage='coverage'
 if($Coverage){
  $coverageReport=Get-ChildItem $artifact -Recurse -Filter coverage.cobertura.xml | Select-Object -First 1
  if(!$coverageReport){throw 'Coverage report is missing.'}
  dotnet tool run reportgenerator "-reports:$($coverageReport.FullName)" "-targetdir:$artifact/html" '-reporttypes:Html;JsonSummary;TextSummary'
  if($LASTEXITCODE -ne 0){throw 'ReportGenerator failed.'}
 }
 $stage='source-check'
 python tools/development/verification.py check $artifact
 if($LASTEXITCODE -ne 0){throw 'Verification inputs changed.'}
 $stage='report'
 python tools/development/verification.py report $artifact --exit-code $testExit
 if($LASTEXITCODE -ne 0){throw "Tests failed; evidence: $artifact"}
 Write-Output "Verification evidence: $artifact"
} catch {
 New-Item -ItemType Directory -Path $artifact -Force | Out-Null
 @{schemaVersion=1;outcome='failed';stage=$stage;message=$_.Exception.Message} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $artifact 'failure.json')
 throw
} finally {
 foreach($name in $names){[Environment]::SetEnvironmentVariable($name,$saved[$name])}
 Pop-Location
}
