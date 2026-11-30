#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
REQFORGE_BIN="${REQFORGE_BIN:-$(cd "$ROOT/../ReqForge" && pwd)/target/debug/reqforge}"
DOCFORGE_DLL="$ROOT/build/bin/DocForge.Cli/Release/net10.0/DocForge.Cli.dll"
EVIDENCE_DIR="$ROOT/build/reqforge-evidence"

echo "=== 1. Building DocForge (Release) ==="
(cd /tmp && dotnet build "$ROOT/DocForge.slnx" -c Release --nologo)

echo "=== 2. Running NUnit Flagship + XDoc tests with TRX + Coverlet Cobertura ==="
rm -rf "$EVIDENCE_DIR"
mkdir -p "$EVIDENCE_DIR"
(
  cd /tmp
  VSTEST_ARTIFACTS_DIRECTORY="$EVIDENCE_DIR" DOCFORGE_TEST_ROOT="$ROOT" DOCFORGE_VERIFICATION=1 DOCFORGE_RUN_DIR=independent \
    dotnet test "$ROOT/tests/DocForge.NUnit/DocForge.NUnit.csproj" -c Release --no-build \
    --filter "FullyQualifiedName~FlagshipSuiteTests|FullyQualifiedName~ReqForgeXDocTests" \
    --results-directory "$EVIDENCE_DIR" \
    --logger "trx;LogFileName=docforge-flagship.trx" \
    --collect:"XPlat Code Coverage"
)

echo "=== 3. Running ReqForge strict closure check on DocForge (flagship tag -> T3_WITNESSED) ==="
"$REQFORGE_BIN" --jobs 4 --config "$ROOT/reqforge.toml" check --strict --format json > "$EVIDENCE_DIR/reqforge-check.json"
jq '{project, summary}' "$EVIDENCE_DIR/reqforge-check.json"

echo "=== 4. Exporting ReqForge closure-bundle.json ==="
"$REQFORGE_BIN" --jobs 4 --config "$ROOT/reqforge.toml" export --format bundle --output "$EVIDENCE_DIR/closure-bundle.json"

echo "=== 5. Building & Auditing DocForge's own manual + full C# API Reference with DocForge ==="
(cd /tmp && dotnet "$DOCFORGE_DLL" audit --config "$ROOT/docs-site/docforge.json" --diagnostics json --output "$EVIDENCE_DIR/docforge-audit.json")
jq '{project, passed, pages, apiMembers, documentedApiMembers, apiDocCoveragePercent, symbols, chunks, graphNodes, graphEdges, estimatedAgentTokens, errorCount, requirements}' "$EVIDENCE_DIR/docforge-audit.json"
jq -e '.passed == true and .errorCount == 0 and .apiMembers > 100' "$EVIDENCE_DIR/docforge-audit.json" >/dev/null

echo "=== 6. Verifying Zero-Server Agent Query on DocForge's own Knowledge Graph ==="
(cd /tmp && dotnet "$DOCFORGE_DLL" query --config "$ROOT/docs-site/docforge.json" --req "DF-AGT-002" --max-tokens 1200 --diagnostics json) | jq '{outcome, message, relatedEdges: .details.relatedEdges}'

echo "=== DocForge Self-Dogfooding PASSED ==="
