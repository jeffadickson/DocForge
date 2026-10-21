param([string]$Filter,[ValidateRange(0,100000)][int]$Iteration=0,[switch]$Coverage,[ValidateRange(1,1024)][int]$Jobs=[Environment]::ProcessorCount)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$artifact=Join-Path $repo ('build/verification/{0:000}/{1}' -f $Iteration,[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $artifact -Force | Out-Null
Push-Location $repo
try {
 $arguments=@('msbuild','build.proj','-t:Verify',"-m:$Jobs",'-nologo','-nr:false',"-p:Jobs=$Jobs","-p:ArtifactDir=$artifact","-p:Coverage=$($Coverage.IsPresent.ToString().ToLowerInvariant())","-bl:$artifact/graph.binlog")
 if($Filter){$arguments+="-p:Filter=$Filter"}
 & dotnet @arguments
 if($LASTEXITCODE -ne 0){throw "Local verification failed; evidence: $artifact"}
} catch {
 @{schemaVersion=1;outcome='failed';message=$_.Exception.Message;jobs=$Jobs} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $artifact 'failure.json')
 throw
} finally {Pop-Location}
