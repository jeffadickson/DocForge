param([Parameter(Mandatory=$true)][ValidateRange(25,300)][int]$Number,[switch]$SkipCommit)
$ErrorActionPreference='Stop'
$env:DOTNET_PROCESSOR_COUNT='2'
$env:DOTNET_gcServer='0'
$env:MSBUILDDISABLENODEREUSE='1'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:UseSharedCompilation='false'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
Push-Location $repo
try {
 if($Number % 25 -ne 0){throw 'Builds and commits are allowed only at multiples of 25.'}
 $run='iterations/runs/evolution-20261019'
 $progress=Get-Content "$run/progress.json" -Raw | ConvertFrom-Json
 if($progress.completed -ne $Number){throw 'Only the current checkpoint may execute.'}
 $parent=(git rev-parse HEAD).Trim()
 python tools/development/evolution_source.py $Number
 if($LASTEXITCODE -ne 0){throw 'Source capture failed.'}
 dotnet build DocForge.slnx -c Release --nologo --disable-build-servers -m:1
 if($LASTEXITCODE -ne 0){throw 'Checkpoint build failed; repair at this checkpoint.'}
 if($Number % 50 -eq 0){
  $artifact=Join-Path $repo ('build/evolution/{0:000}/{1}' -f $Number,[guid]::NewGuid().ToString('N'))
  New-Item -ItemType Directory -Path $artifact -Force | Out-Null
  $env:DOCFORGE_TEST_ROOT=$repo;$env:DOCFORGE_CHECKPOINT="$Number";$env:DOCFORGE_RUN_DIR=$run
  dotnet test tests/DocForge.NUnit/DocForge.NUnit.csproj -c Release --no-build --no-restore --settings tools/development/coverage.runsettings --collect 'XPlat Code Coverage' --logger 'trx;LogFileName=results.trx' --results-directory $artifact
  $testExit=$LASTEXITCODE
  $coverage=Get-ChildItem -LiteralPath $artifact -Recurse -Filter coverage.cobertura.xml | Select-Object -First 1
  if(!$coverage){throw 'Coverlet did not produce coverage.'}
  dotnet tool run reportgenerator "-reports:$($coverage.FullName)" "-targetdir:$artifact/html" '-reporttypes:Html;JsonSummary;TextSummary'
  if($LASTEXITCODE -ne 0){throw 'Report generation failed.'}
  python tools/development/evolution_evidence.py $repo $Number $artifact $parent $testExit
  if($LASTEXITCODE -ne 0 -or $testExit -ne 0){throw 'Repair this test checkpoint before continuing.'}
 }else{
  $inputSnapshot=Get-Content "$run/checkpoints/$('{0:000}' -f $Number)-inputs.json" -Raw | ConvertFrom-Json
  @{schemaVersion=1;checkpoint=$Number;outcome='passed';buildSucceeded=$true;sourceParent=$parent;sourceDigest=$inputSnapshot.digest;tests=$null} | ConvertTo-Json | Set-Content "$run/checkpoints/$('{0:000}' -f $Number).json"
 }
 python tools/development/evolution_source.py $Number --check
 if($LASTEXITCODE -ne 0){throw 'Source changed after verification; repeat this checkpoint.'}
 if(!$SkipCommit){
  python tools/development/evolution_commit.py $Number
  if($LASTEXITCODE -ne 0){throw 'Checkpoint commit failed.'}
 }
 if($Number -eq 300){
  python tools/development/evolution_audit.py
  if($LASTEXITCODE -ne 0){throw 'Final audit failed; do not push.'}
  python tools/development/evolution_release.py
  if($LASTEXITCODE -ne 0){throw 'Final evidence distillation failed.'}
 }
}finally{Pop-Location}
