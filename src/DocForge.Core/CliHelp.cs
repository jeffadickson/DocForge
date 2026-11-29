namespace DocForge;
public static class CliHelp
{
 public const string Text = """
DocForge commands
  init                         Create a two-page native project without overwriting files
  build                        Build the selected configuration
  audit [--output FILE]        Build and audit docs, API coverage, requirements closure, and agent corpus
  query [--term Q] [--req ID] [--symbol S] [--max-tokens 4000]
                               Retrieve token-budgeted context shards & knowledge graph neighbors for AI agents
  clean-staging [--apply]       Report abandoned stages; explicitly delete eligible stages older than 24 hours
  serve                        Build and watch; defaults to 127.0.0.1:8080
  assess --source DIR          Statically inspect migration inputs without executing Python
  capabilities                 Show versioned native and bridge feature boundaries
  verify-manual --manifest FILE [--corpus FILE]
                               Build and compare explicit expected semantics
  lock-python --wheelhouse DIR Explicitly lock the configured interpreter and package artifacts
  refresh-input --url HTTPS --output FILE [--timeout 30] [--max-bytes 16777216]
                               Download only on explicit refresh; review the hash receipt
Shared: --config FILE --strict --diagnostics json --help --version
Preview: --host IP --port NUMBER
Assessment/capabilities: --output FILE
Configuration paths resolve relative to the selected config; default is ./docforge.json only.
""";
}
