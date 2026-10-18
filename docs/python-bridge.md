# Python bridge

Native mode never launches Python. Sphinx mode explicitly permits the configured interpreter to execute conf.py, extensions and autodoc with the user's process permissions. The subprocess is not a security sandbox.

The bridge targets Sphinx 9.1.0. It verifies the interpreter version and complete installed distribution set before importing project configuration. Payload files are checked against installed RECORD hashes; locks also identify original wheel SHA-256 values and payload fingerprints. No build installs dependencies.

Prepare an isolated environment and download matching wheels, including installer packages reported by pip freeze --all. Then create a bridge configuration with mode=sphinx, python.enabled=true, a full or configuration-relative executable path, environmentLock path and positive timeoutSeconds. Run:

~~~text
docforge lock-python --config bridge.json --wheelhouse build/sphinx-wheels
docforge build --config bridge.json --diagnostics json
~~~

Lock creation is an explicit refresh operation. Normal builds verify the existing lock and do not modify it. The configured timeout covers verification and the Sphinx process. Cancellation terminates the managed process tree and drains both output streams. Arguments are passed without a shell. Strict mode maps to nitpicky references and warnings-as-errors.

Private cache evidence records the executable and lock paths. Published bridge evidence records versions, fingerprints, raw exit status and truncation/redaction metadata without local executable paths. Known secret-valued environment variables are redacted across log chunk boundaries; arbitrary unknown secrets printed by an extension cannot be inferred automatically.

Static assessment reads Python files as text and never runs this bridge. A synthetic fixture is useful interoperability evidence but does not satisfy the real-manual gate. verify-manual --corpus requires a real-manual descriptor with pinned sources, license provenance and representative scope; bridge evidence remains distinct from native compatibility.
