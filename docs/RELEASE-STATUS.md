# Research Preview release status

The maintainer approved this Research Preview on December 10, 2026. The portable
distribution contains the application, integrity-checking launcher, operational
resources, licenses and the two supported persistent Relate datasets.

Windows validation covered standard-user launch, dataset admission, deterministic
G02 Guided investigation, optional local AI readiness, and the same recorded-task
question on both G02 and G02-VAR-01. Both manual SMITH runs returned
EXPERIMENTAL_SUPPORTED_TYPED with 9/9 supported claims, 9/9 answer coverage and
7/9 narrative coverage. Graph layouts, progressive exploration, evidence inspection
and conversation interactions were manually exercised. Original execution receipts
were reconciled privately against the published package identity.

Earlier testing encountered a VAR planning timeout and a conversation text-click
crash. The text-click crash was corrected and its focused Windows regression
passed. The later manual G02/VAR continuation succeeded with unchanged execution
budgets; the earlier timeout remains part of the historical limitations. This
preview does not guarantee latency or unrestricted question coverage.

Guided is deterministic and G02-only. SMITH is experimental and optional; its
planner may use the approved local model while answer rendering can use validated
claims deterministically. Runtime readiness, model residency, investigation
admission, claim support, answer coverage and narrative coverage are distinct.
Recorded evidence does not establish execution, maliciousness or global absence.
Production use and arbitrary dataset generalization are outside the supported scope.

See [Setup](SETUP.md), [Troubleshooting](TROUBLESHOOTING.md) and
[release notes](RELEASE-NOTES.md). Detailed private validation evidence is excluded.
