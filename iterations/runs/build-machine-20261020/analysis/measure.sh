set -eu
cd /home/jeffd/docforge-build-20261020/repo
export MSBUILDDISABLENODEREUSE=1
for spec in 1-a 4-a 4-b 1-b; do
 jobs=${spec%%-*}
 dir=build/verification/timing-$spec
 mkdir -p "$dir"
 date -u +%FT%T.%NZ > "$dir/wall-start.txt"
 dotnet msbuild build.proj -t:Verify -nr:false -m:$jobs -p:Jobs=$jobs '-p:Filter=FullyQualifiedName~BuildToolCases|FullyQualifiedName~ReviewVerification|FullyQualifiedName~ParallelBuildCases' -p:ArtifactDir="$dir" -bl:"$dir/graph.binlog" > "$dir/console.log" 2>&1
 date -u +%FT%T.%NZ > "$dir/wall-end.txt"
done
for stage in cold warm; do
 dir=build/verification/incremental-$stage
 mkdir -p "$dir"
 dotnet build DocForge.slnx -c Release --disable-build-servers -m:4 -p:BuildRoot=/home/jeffd/docforge-build-20261020/repo/build/incremental-workspace -bl:"$dir/compile.binlog" > "$dir/console.log" 2>&1
done
