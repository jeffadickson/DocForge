# Coverage and requirement validation — 200 iterations

Continuation from pushed 4d184d6. The uncompleted input-mutations setup remains
preserved in its original directory. The requested schedule is 200 explicit input/oracle
contracts, with builds every 10 iterations, reviews every 15, and a final deep
review before the closing commit. Individual corpus rows are test additions, not
claims of 200 product features. Local commits retain batches. No hosted CI runs.

Twenty prior claims were already reopened in the working tree because their
shared source scope changed. Only evidence-backed claims will be reclosed after
fresh clean-candidate Windows/Linux full receipts. Broader product gates remain
open. The user subsequently requested removal of the optional fuzzing additions. No completed campaign is claimed.

Current progress: 40 of 200 input contracts are authored. Checkpoints 10, 20,
30 and 40 passed their focused graphs. This is an interim push requested by the
user, not completion of the 200-iteration schedule.

## Verification after optional-tool removal

The full Windows graph passed with 735 tests, zero failures and seven skips.
Core/CLI coverage was 91.8% lines (1721/1873) and 78.1% branches (2345/3001).
Build-helper and test code are outside the collector scope. Coverage is execution
measurement, not proof that every requirement is satisfied.

The exact seven reasons remain in the retained TRX: two historical-run-only
guards, three unavailable filesystem-link privileges, and two opt-in Python/
Sphinx integrations. No completed optional campaign is claimed.

[Full report](checks/040/57b35984375e45c894a283a4bc633bb0/verification.json),
[TRX](checks/040/57b35984375e45c894a283a4bc633bb0/results.trx),
and [coverage summary](checks/040/57b35984375e45c894a283a4bc633bb0/Summary.json)
retain the actual source digests. Raw logs, binary logs and all collector artifacts
remain locally under build/verification/mutation-040-57b35984375e45c894a283a4bc633bb0.
The capture's source parent is6478898; source comparison passed against the
actual edited tree. This is not a clean-candidate cross-platform closure receipt.

Removal commit1aebbce was pushed while the full run finished. No requirement was
newly closed. The requested 200-iteration schedule remains at40 authored cases;
subsequent work needs renewed acceptance evidence before any canonical closure.
