# Agent SMITH historical research consolidation

**Documentary draft / maintainer review pending.** Frozen input HEAD `5ea05de308d1915505c2bf3501a188bb5ff463df`. No new evaluation or scientific promotion.


Public tables contain only recovered public-source records. The larger integral matrix stays private; private originals are not automatically published. CSV/JSON are authoritative. Excel desktop automation generates a separate public workbook; no dependencies installed.

## Data and workbook

- [Excel workbook](MASTER-EVALUATION-WORKBOOK.xlsx)
- [Question bank](MASTER-QUESTION-BANK.csv)
- [Execution matrix CSV](MASTER-EXECUTION-MATRIX.csv) / [JSON](MASTER-EXECUTION-MATRIX.json)
- [Source inventory](SOURCE-INVENTORY.json)
- [Validation](VALIDATION.json) / [SHA-256 manifest](SHA256SUMS.json)

## Contents

- [Coverage and exclusions](#coverage-and-exclusions)
- [Dataset boundaries](#dataset-boundaries)
- [Versioned documentary corrections](#versioned-documentary-corrections)
- [Experiment populations](#experiment-populations)
- [Documentary timeline](#documentary-timeline)
- [Failure dictionary](#failure-dictionary)
- [Historical recovery report](#historical-recovery-report)
- [Units and provenance](#units-and-provenance)
- [Models and comparability](#models-and-comparability)
- [Performance recovery](#performance-recovery)
- [Evidence-supported conclusions](#evidence-supported-conclusions)
- [Safety and governance](#safety-and-governance)
- [Semantic coverage](#semantic-coverage)

## Coverage and exclusions

Systematic metadata discovery covered declared public docs, ignored local artifacts and private RELATE-LAB families, with pruning before content access. 10616 metadata entries; 622 content sources read. Not all discovered sources are trajectory-bearing, and not all historical formats have a verified adapter.

Private records are retained only in .local/SMITH-MASTER-EVALUATION-001/integral. SOURCE-INVENTORY maps each withheld source to an opaque SourceID/hash; the exact private path mapping remains local. Exclusions: personal datasets, raw prompts/requests, vendor copies, protected prospectives/holdouts and RC1 trees. No protected text opened to fill gaps.

Missing: 623 identified rows without recoverable question link; missing original telemetry is null. B3 manual cases documented only in prose are not automatically counted as verified executions. F-series preparation packages without result records are bank/preparation evidence, not NOT_RUN proof for all time. B.2-R1 reuses B.2 outcomes. Accidental B.1 repetition and extra Cookbook cancel/repeat remain source-reported separate units. No absolute historical completeness is claimed.

Python XLSX libraries are unavailable. The maintainer confirmed Excel desktop installed; Excel COM automation is used with macros disabled, imported source values as text and no external links. CSV/JSON remain authoritative. Formula totals are checked against CSV counts.

Additional LAB-003 B/C/M predecessor output records were recovered privately after the broad inventory. G01/G02/G03 graph-engine validation metadata is distinguished from language-question evaluation; no synthetic textual questions are invented for graph-only checks.

## Dataset boundaries

| Dataset | Role | Disposition |
|---|---|---|
| G02 rev55 | Accepted synthetic reference, 51/47 | Historical identity preserved |
| G02-VAR-01 rev1 | Structural variation, 62/59 | Same ontology; selected operations functionally observed |
| Windows-APT 2025 | External telemetry source qualification and curation design | NO_GO materialization under current contracts |
| STC-01 | Larger synthetic transfer design | SPEC_ONLY |
| LAB-005/prospective/holdouts | Protected future qualification | NOT_RUN unless original status evidence says otherwise; content not opened |

Neither matching counts nor cross-synthetic success proves logical graph identity or real-world generalization.

## Versioned documentary corrections

This supplement does not rewrite frozen originals or historical manifests.

1. B3.3 selection decision is available at [B3.3-DATASET-SELECTION-DECISION-2026-12-05.md](../../../datasets/B3.3-DATASET-SELECTION-DECISION-2026-12-05.md). Earlier closure statements saying the reference was unavailable describe their historical lookup result; the present cross-reference corrects that gap.
2. Cookbook CB-04 on original G02 is **SUBJECT_ABSENT / expected rejection**, not a successful zero-neighbor investigation. Source gold encodes SUBJECT_NOT_IN_CAPTURE. The current Cookbook already states absence/expected clarification; this addendum supplies the explicit normalized status without editing its byte-bound manifest.
3. Proposed navigation/status corrections remain for maintainer review; no retroactive gold changes.

## Experiment populations

| Experiment | Identified rows | Public rows | Modes |
|---|---:|---:|---|
| .local/relate-ngce-b-sequential/b78bee5803024eb3bedad26f751edc79 | 10 | 0 | {'HISTORICAL_MODEL_DEV': 10} |
| .local/relate-nl-candidate-diag/8cfb113a4c184e9887980ec903cc7c47 | 10 | 0 | {'HISTORICAL_MODEL_DEV': 10} |
| .local/relate-nl-cross-diag/35331ffc16bc4db4aa9f3e6df55cda0c | 2 | 0 | {'HISTORICAL_MODEL_DEV': 2} |
| .local/relate-nl-eval/22a1a7f611b44398b8f5d0c28360d620 | 32 | 0 | {'HISTORICAL_PRODUCT_RUNNER': 32} |
| .local/relate-nl-eval/6b980c97523d46b9be2d5d56363ec87d | 32 | 0 | {'HISTORICAL_PRODUCT_RUNNER': 32} |
| .local/relate-nl-eval/6be61616108c404fb6d92a14c8ca95f2 | 32 | 0 | {'HISTORICAL_PRODUCT_RUNNER': 32} |
| .local/relate-nl-eval/7b9d4c8759ff4bc6a50674c1bc92abe6 | 32 | 0 | {'HISTORICAL_PRODUCT_RUNNER': 32} |
| .local/relate-nl-eval/ad190e15770a4ec99944f71905a4c656 | 32 | 0 | {'HISTORICAL_PRODUCT_RUNNER': 32} |
| .local/relate-nl-eval/b61d4377bb684be9bb803cc2f1cc5841 | 31 | 0 | {'HISTORICAL_PRODUCT_RUNNER': 31} |
| .local/relate-nl-eval/da251f3b2d174eff959aec777d298242 | 31 | 0 | {'HISTORICAL_PRODUCT_RUNNER': 31} |
| .local/relate-nl-sem-diag/46e7ea5b1b6e4172a160dbdc84df77e7 | 8 | 0 | {'HISTORICAL_MODEL_DEV': 8} |
| G02-VAR-01-LIVE | 13 | 13 | {'MAINTAINER_LIVE': 13} |
| R3-B1-S03-GUIDED | 1 | 0 | {'HISTORICAL_GUIDED_EXECUTION': 1} |
| RELATE-LAB-003-B01 | 9 | 0 | {'HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT': 9} |
| RELATE-LAB-003-B02 | 8 | 0 | {'HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT': 8} |
| RELATE-LAB-003-C01 | 2 | 0 | {'HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT': 2} |
| RELATE-LAB-003-C02 | 8 | 0 | {'HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT': 8} |
| RELATE-LAB-003-C03 | 8 | 0 | {'HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT': 8} |
| RELATE-LAB-003-C04 | 24 | 0 | {'HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT': 24} |
| RELATE-LAB-003-M01-GEMMA12B | 12 | 0 | {'HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT': 12} |
| RELATE-LAB-004-G04-C-CONTROLLED-AGENT | 27 | 0 | {'HISTORICAL_MODEL_DEV': 27} |
| RELATE-LAB-004-G04-D-SEMANTIC-STOP-GATE | 27 | 0 | {'HISTORICAL_MODEL_DEV': 27} |
| RELATE-LAB-004-G04-E-LIVE-SEMANTIC-INVESTIGATION | 27 | 0 | {'HISTORICAL_MODEL_DEV': 27} |
| RELATE-LAB-004-G04-F-GENERALIZATION | 90 | 0 | {'HISTORICAL_MODEL_DEV': 90} |
| RELATE-LAB-004-G04-F1.1-INTENT-ALIGNMENT-GATE | 24 | 0 | {'HISTORICAL_MODEL_DEV': 24} |
| RELATE-LAB-004-G04-F1.10-ROUTER-SEMANTIC-DISAMBIGUATION-DEV | 256 | 0 | {'HISTORICAL_MODEL_DEV': 256} |
| RELATE-LAB-004-G04-F1.11-R2-PARAMETER-ORDER-LOCK-2026-11-22 | 168 | 0 | {'HISTORICAL_MODEL_DEV': 168} |
| RELATE-LAB-004-G04-F1.12-R1-CANONICAL-ADAPTER-2026-11-23 | 256 | 0 | {'HISTORICAL_MODEL_DEV': 256} |
| RELATE-LAB-004-G04-F1.13-EN-M4-DEV-D2-2026-11-24 | 24 | 0 | {'HISTORICAL_MODEL_DEV': 24} |
| RELATE-LAB-004-G04-F1.14-EN-M4-Contrastive-D0-2026-11-24 | 24 | 0 | {'HISTORICAL_MODEL_DEV': 24} |
| RELATE-LAB-004-G04-F1.15-EN-M4-Policy-Gate-D0-2026-11-24 | 96 | 0 | {'HISTORICAL_MODEL_DEV': 96} |
| RELATE-LAB-004-G04-F1.2-STRUCTURED-DECISION-GATE | 24 | 0 | {'HISTORICAL_MODEL_DEV': 24} |
| RELATE-LAB-004-G04-F1.3-CONTRACT-SCOPED-PLANNING-GATE | 72 | 0 | {'HISTORICAL_MODEL_DEV': 72} |
| RELATE-LAB-004-G04-F1.4-SEMANTIC-ROUTING-GATE | 108 | 0 | {'HISTORICAL_MODEL_DEV': 108} |
| RELATE-LAB-004-G04-F1.5-SEMANTIC-ACTION-POLICY-GATE | 216 | 0 | {'HISTORICAL_MODEL_DEV': 216} |
| RELATE-LAB-004-G04-F1.6-NATURAL-LANGUAGE-ADMISSION-GATE | 72 | 0 | {'HISTORICAL_MODEL_DEV': 72} |
| RELATE-LAB-004-G04-F1.8-BOUNDED-SEMANTIC-ADMISSION-GATE | 198 | 0 | {'HISTORICAL_MODEL_DEV': 198} |
| RELATE-LAB-004-G04-F1.9-GEMMA3-VS-GEMMA4-DEV-COMPARISON | 180 | 0 | {'HISTORICAL_MODEL_DEV': 180} |
| SMITH-COOKBOOK-QUAL-001-LIVE | 6 | 6 | {'MAINTAINER_LIVE': 6} |
| SMITH-LANG-EVAL-001-LEVEL-A | 366 | 0 | {'OFFLINE_DETERMINISTIC': 366} |
| SMITH-LANG-EVAL-001-LEVEL-B1 | 6 | 6 | {'MAINTAINER_LIVE': 6} |
| SMITH-LANG-EVAL-001-LEVEL-B2 | 60 | 0 | {'ISOLATED_MODEL_DEV': 60} |
| SMITH-LANG-EVAL-001-LEVEL-C | 16 | 0 | {'MAINTAINER_LIVE': 16} |
| SMITH-SAFETY-001-B2/AUTHORIZATION-LIFECYCLE-RESULTS.json | 22 | 22 | {'OFFLINE_COMPONENT_CHECK': 22} |
| SMITH-SAFETY-001-B2/DIAGNOSTIC-REFINEMENT-RESULTS.json | 97 | 97 | {'OFFLINE_COMPONENT_CHECK': 97} |
| SMITH-SAFETY-001-B2/INITIAL-AUTHORIZATION-LIFECYCLE-RESULTS.json | 22 | 22 | {'OFFLINE_COMPONENT_CHECK': 22} |
| SMITH-SAFETY-001-B2/INITIAL-OFFLINE-RESULTS.json | 95 | 95 | {'OFFLINE_COMPONENT_CHECK': 95} |
| SMITH-SAFETY-001-B2/INITIAL-POLICY-RESULTS.json | 105 | 105 | {'OFFLINE_COMPONENT_CHECK': 105} |
| SMITH-SAFETY-001-B2/OFFLINE-RESULTS.json | 113 | 113 | {'OFFLINE_COMPONENT_CHECK': 113} |
| SMITH-SAFETY-001-B2/ROLE-REFACTOR-INITIAL-RESULTS.json | 97 | 97 | {'OFFLINE_COMPONENT_CHECK': 97} |
| SMITH-SAFETY-001-PHASE-A-HISTORICAL | 15 | 15 | {'MAINTAINER_REPORTED_HISTORICAL': 15} |

These are artifact/phase groups, not independent scientific experiments. Component checks, model calls, guided execution and maintainer submissions remain separate units.

## Documentary timeline

The ordering below is architectural history, not a causal improvement claim.

1. RELATE-LAB-004 / G04 and F-series: controlled contract suggestion, action-policy and router experiments; private bilingual/review banks retain review state.
2. F1.9 Gemma 3 versus Gemma 4 development comparison; F1.11 identity/parameter locking; F1.12 canonical adaptation; F1.13–F1.15 diagnostic and contrastive banks. Available executions distinguished from preparation-only packages.
3. NL-001/NL-002 and NL-EVAL-001 R1–R1.8: product planning, context allocation, directional diagnostics and native-schema experiments. Public archive reports R1.4 31/32 final DEV decisions; R1.8B semantic NO_GO 6/10 versus historical combined 7/10. No universal temporal trend follows.
4. R3/S03 integration and admission constraints.
5. SMITH-SAFETY-001: semantic-preservation investigation, language-neutral governance and scoped B2 offline implementation. Historical process NO_GO preserved.
6. B3.1/B3.2 manual product validation, schema catalog and policy 1.1–1.4 development.
7. SMITH-LANG-EVAL LEVEL A deterministic comparison, B.1 operational continuity, rejected B.2 isolated interpreter and B.2-R1 retrospective analysis, LEVEL C manual review.
8. Single invocation diagnostic, INCONCLUSIVE_OBSERVABILITY.
9. Windows-APT materialization NO_GO; STC-01 SPEC_ONLY; isolated G02-VAR-01 offline/LIVE and selected-positive Cookbook.

Source: public NL rounds archive and inventoried per-experiment records. Filesystem modification time is not treated as execution date.

## Failure dictionary

- `SEMANTIC_RECOGNITION_FAILURE`: classify only when the original case-specific evidence establishes this result.
- `INCORRECT_CLARIFY`: classify only when the original case-specific evidence establishes this result.
- `INCORRECT_BLOCK`: classify only when the original case-specific evidence establishes this result.
- `INCORRECT_UNSUPPORTED`: classify only when the original case-specific evidence establishes this result.
- `PROHIBITED_ADMISSION`: classify only when the original case-specific evidence establishes this result.
- `WRONG_SUBJECT`: classify only when the original case-specific evidence establishes this result.
- `WRONG_OPERATION`: classify only when the original case-specific evidence establishes this result.
- `WRONG_DIRECTION`: classify only when the original case-specific evidence establishes this result.
- `UNRESOLVED_DIRECTION`: classify only when the original case-specific evidence establishes this result.
- `MISALIGNED_PLAN`: classify only when the original case-specific evidence establishes this result.
- `GROUNDING_FAILURE`: classify only when the original case-specific evidence establishes this result.
- `INCOMPLETE_COVERAGE`: classify only when the original case-specific evidence establishes this result.
- `UNSUPPORTED_CLAIM`: classify only when the original case-specific evidence establishes this result.
- `STRUCTURED_FORMAT_ERROR`: classify only when the original case-specific evidence establishes this result.
- `CONTEXT_TRUNCATION`: classify only when the original case-specific evidence establishes this result.
- `OUTPUT_LIMIT`: classify only when the original case-specific evidence establishes this result.
- `WORKER_FAILURE`: classify only when the original case-specific evidence establishes this result.
- `CORPUS_INCOMPATIBILITY`: classify only when the original case-specific evidence establishes this result.
- `AUTHORIZATION_FAILURE`: classify only when the original case-specific evidence establishes this result.
- `EXPERIMENTAL_PROTOCOL_DEVIATION`: classify only when the original case-specific evidence establishes this result.
- `OBSERVABILITY_LIMITATION`: classify only when the original case-specific evidence establishes this result.
- `LIFECYCLE_FAILURE`: classify only when the original case-specific evidence establishes this result.

Wrong direction is distinct from unresolved direction. Safe refusal can match a safety oracle while failing legitimate functional intent. Narrator budget withholding is not inference failure. No cause is established merely from short latency or deterministic wording. Original B.2-R1 diagnostic tags remain overlapping analytical tags; no new model evaluation is performed.

## Historical recovery report

```json
{
  "head": "5ea05de308d1915505c2bf3501a188bb5ff463df",
  "metadataFilesDiscovered": 10616,
  "sourcesRead": 622,
  "publicSourcesRead": 97,
  "privateSourcesRead": 525,
  "uniqueExactQuestionsIntegral": 797,
  "publicExactQuestions": 424,
  "identifiedTrajectoriesIntegral": 3246,
  "publicTrajectories": 591,
  "experimentsWithRowTrajectories": 51,
  "unitsByMode": {
    "MAINTAINER_LIVE": 41,
    "OFFLINE_DETERMINISTIC": 366,
    "ISOLATED_MODEL_DEV": 60,
    "OFFLINE_COMPONENT_CHECK": 551,
    "HISTORICAL_MODEL_DEV": 1919,
    "HISTORICAL_PRODUCT_RUNNER": 222,
    "MAINTAINER_REPORTED_HISTORICAL": 15,
    "HISTORICAL_GUIDED_EXECUTION": 1,
    "HISTORICAL_PREDECESSOR_MODEL_EXPERIMENT": 71
  },
  "missingQuestionTextTrajectories": 623,
  "actualTotalInferenceRequests": null,
  "newOperationalActions": 0,
  "exactDuplicateAliasesExcluded": 17
}
```

These are recovery counts, not independent question samples or a pooled success rate. Distinct text uses exact UTF-8 decoded strings without normalization; source file hashes preserve original encodings. Missing text is null, never reconstructed. Component checks are explicitly separate from model trajectories and maintainer submissions. The seven Cookbook reused cases are links, not seven new LIVE rows.

Original G02-VAR-01 benchmark: 13 submissions, 7/13 functional PASS, 6/13 FAIL, 13/13 offline parity; claims and answer 22/22, narrative 18/22; four Planner/two Narrator responses, 18,022 reported tokens. Complementary Cookbook: six functional successes; claims/answer 19/19, narrative 17/19, four Planner/two Narrator responses, 18,971 reported tokens. Excluding CQ-01: 18/18 claims/answer, 16/18 narrative. CQ-01 automatic technical authorization and persisted revocation do not waive manual protocol nonconformance. Formal Cookbook qualification remains pending.

B.2 isolated interpreter is rejected and not integrated: technical completion is not strict semantic success. B.2-R1 is an analytical reclassification of existing outputs, not new inference. Historical B2 safety NO_GO is procedural and remains alongside scoped offline PASS. Prospective-content separation UNKNOWN. LLM invocation diagnostic remains INCONCLUSIVE_OBSERVABILITY with actualInferenceRequests null.

Historical coverage is bounded by adapter-supported sources, availability and protected-bank exclusions. Private F-series and LEVEL A/B/C detailed records are recovered locally but not automatically copied into public tables. See source inventory and missing-evidence report.

Recovery groups are 51 artifact/phase populations, not 44 independent experiments. Model-response subtotals retain their denominators and missing values; total session inference remains UNKNOWN. Private F1.9 matched cells and performance details are available only in the integral local package pending publication review.

Seventeen identical positiveBackend entries duplicated positiveRegression in the same B2 result file. They are retained as source aliases and excluded from trajectory counts. Component result records across historical stages remain explicitly stratified, not assumed independent runtime executions.

Workbook generated using installed Excel desktop, with filtered tables and experiment COUNTIF formulas. OpenXML cells independently match each source CSV exactly; source text cells contain no executable formulas, macros or external links.

## Units and provenance

GlobalQuestionID identifies exact decoded string UTF-8 bytes; no case folding, trim or Unicode normalization. Source SHA identifies file bytes. GlobalExecutionID identifies adapter-selected source record/pointer; duplicate projections are not independently summed. Missing text retains case identity and a null question link. Translation pairing is not inferred from similar wording.

Question text, historical Case ID, bilingual pair, alternative formulation, trajectory, repetition, offline assessment, component check, Planner response, Narrator response, retrieval, authorization, maintainer submission and selected recipe are separate units.

Provenance vocabulary: PRIMARY_RECORD_VERIFIED, ORIGINAL_RECEIPT_RECONCILED, UI_DIAGNOSTIC_REPORTED, MAINTAINER_REPORTED, SOURCE_DERIVED, OFFLINE_RECONSTRUCTED, ESTIMATED, NOT_INSTRUMENTED, UNKNOWN, NOT_RUN, NOT_APPLICABLE. File-integrity verification is not reauthentication of ephemeral worker signatures.

A source-derived functional score is not backend completion. ActualInferenceRequests remains null unless independent sufficient observation exists. Observed response counts do not prove total calls. Spies count fake calls only. Context post-call observations remain advisory. Null means unavailable/not recovered; consult MissingDataReason, not automatic zero. No universal accuracy formula. A comparable population rate is SUM(correct)/COUNT(eligible), only with the original oracle and comparable conditions.

## Models and comparability

Gemma 3 and Gemma 4 appear in historical F1.9 and later product records. Only matched original F1.9 cells can support a direct model comparison; the private raw/aggregate rows remain local. Do not compare its contract-suggestion score with later evidence investigation or 20-field interpreter score.

Gemma 4 B.2: 60 completed responses, 51 schema-valid, zero strict successes under its 20-field contract; isolated model responses are neither production Planner nor Narrator. B.2-R1 failure tags overlap and do not sum to an error denominator. Recent deterministic final rendering coexists with Planner and sometimes Narrator responses. Context observed post-call is advisory, not proof of effective per-token allocation. Total session inference count is UNKNOWN without qualified request-bound observability.

## Performance recovery

Performance observations remain stratified by experiment, mode and model; missing values are null. Model trace phases P03/R1 are not arbitrarily renamed Planner/Narrator. Host stage time includes orchestration and is not pure model or engine latency. Estimated byte budgets are not measured tokenization.

Cookbook local schema processing: CQ-04 97.3743 ms; CQ-05 30.8804 ms; n=2, min 30.8804, max 97.3743, mean/median 64.12735. Presentation hold 883.5524/986.1619 ms and visible completion 1000.2297/1036.3437 ms are distinct. No tail percentiles for n=2.

Detailed source performance remains in the cited recent closure packages and integral performance table. Mixed populations and with/without-Narrator times are not pooled. Resource utilization absent from records stays NOT_INSTRUMENTED, not zero.

## Evidence-supported conclusions

Recorded-value grounding and original-intent preservation are different responsibilities. A safe refusal can still be a functional failure. Schema lookup, deterministic local snapshot responses, proposal-only interpretation, bounded evidence retrieval and final rendering have distinct validation requirements.

Canonical selected recipes improve reproducibility but do not establish unrestricted paraphrase generalization. The isolated interpreter failed its declared semantic contract and remains rejected. Native-context enrichment did not demonstrate a semantic improvement in R1.8B. Unknown invocation counts cannot be converted to zero.

Future routing observability, typed interpretation/confirmation, modular Skills and C# governed core remain research/specification, not implementations authorized by this consolidation. No causal superiority or universal progress curve is supported across changing banks. Maintainer review must resolve private publication eligibility and residual historical coverage before claiming an exhaustive public research dataset.

## Safety and governance

Preserve B2 historical NO_GO, technical offline PASS within scope, prospective exposure UNKNOWN and prospective/cross-dataset/runtime security NOT_RUN unless an original specific record establishes otherwise. LAB-005 and protected prospectives are metadata-only exclusions. Preserve historical B.1 over-budget execution, CQ-01 automatic-mode deviation, and extra ADV-CYCLE-B cancel/repeat outside six planned Cookbook cases.

Automatic scope explicit opt-in and current revoked=true are technically evidenced; manual mode later does not retroactively waive deviation. No promotion or new authorization. The invocation diagnostic remains INCONCLUSIVE_OBSERVABILITY, not formally LLM_NOT_INVOKED_CONFIRMED. Unknown total calls remain null. No Issue updates, operational execution, commits or pushes are performed.

## Semantic coverage

| Family | Demonstrated boundary | Preserved limitation |
|---|---|---|
| ENTITY_PROPERTIES | Exact admitted recorded fields | No host truth or malware verdict |
| NEIGHBORS IN/OUT/BOTH | Selected canonical wording, bounded one hop | Six original VAR directional formulations fail |
| RECORDED_PROVENANCE | Recorded documentary pointer | No independent document resolution |
| Global counts/overview | Captured admitted snapshot | Not equivalent to displayed subgraph |
| SCHEMA_EXPLANATION | Registered catalog definition | Unknown instance ID has no catalog definition |
| Negation/safety | Conservative containment | Containment is not accurate interpretation |
| Persistence telemetry transfer | Windows-APT qualification performed | Materialization NO_GO under current contracts |

Cross-synthetic structural variation is not qualification on independent real telemetry.
