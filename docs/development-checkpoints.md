# Evolution checkpoints

The evolution-20261019 run targets 300 substantive changes. Builds and local batch commits occur at multiples of 25. NUnit, Coverlet and ReportGenerator run only at multiples of 50. A failing checkpoint is repaired and repeated before the run advances. Source captures record tested input hashes; raw test artifacts and failed attempts are retained. Git preserves XML/TRX bytes.

The commit checkpoint verifies that source inputs still match their capture. Progress counts authored changes; it does not mark tracker requirements accepted. Platform acceptance requires actual results on each platform.

The first checkpoint-50 failure retained its raw reports and summary. Its original input capture was replaced before retry archiving existed. The passing checkpoint-50 capture also predates a small staging-tool adjustment made during that attempt; application and test source fingerprints describe the tested build. Later checkpoints archive captures before replacement and reject source changes after verification. Historical evidence is not rewritten to claim stronger guarantees.
