# WinPersistScope — Foundational Research Report

**Stage 6 of 6 — Technical Roadmap (Deliverable G), Research Decision Memo (Deliverable H), synthesis and answer to the final research question**

[Research index](../README.md) · [Bibliographic references (BibTeX)](references.bib)

> **Editorial context, December 8, 2026:** English translation of the historical research completed on November 7, 2026. This study predates the Relate Edition implementation. Its proposed PowerShell architecture, version labels, licensing observations and unverified hypotheses describe the original research context, not the present release or a new qualification. The original bibliography is retained in its source language. No new literature review or experimental validation has been performed for this edition.

- **Consultation date:** November 7, 2026.
- **Scope:** Research closure, consolidating Stages 1–5 without new technical sources except checking a URL discrepancy (Section 8).
- **Original companion files:** consolidated traceability matrix (59 rows, R1–R59, seven columns); consolidated BibTeX (84 entries: 24 Stage 3 works and 60 technical sources from Stages 1, 2 and 5); consolidated bibliography CSV (84 rows, eleven columns). Only the report and BibTeX are included in this editorial edition.
- **Original status:** Research document intended for independent model audit. No repository changes were made by the original research. All recommendations were proposals for assessment before implementation.
- **Original intended use:** Future incorporation into project research documentation subject to maintainer review and decision.

## 1. Executive Summary

1. **Existing tools.** Mature persistence inventory tools already exist: Autoruns (proprietary, v14.3 in June 2026), PersistenceSniper (MIT + Commons Clause), Trawler (MIT), osquery and Velociraptor. Sigma, Chainsaw and Hayabusa cover log analysis under copyleft licenses. Replacing Autoruns is not a defensible objective (Stage 2).
2. **Project status at the research date.** The development branch contains a read-only scanner (Startup, Run/RunOnce, opt-in Scheduled Tasks), report format 0.1.2, two experimental rules (WPS-P001 and WPS-P002), synthetic fixtures and CI on PowerShell 5.1 and 7. No effectiveness claim is made, consistent with the literature requirements.
3. **Defensible gap, still hypothetical.** Rather than another scanner, an MIT-licensed read-only tool that declares coverage and gaps, separates observations from indicators, produces an auditable and reproducible evidence contract, and can operate without administrator privileges. Each aspect is a hypothesis (H1–H5, Stage 2); none was tested against existing tools.
4. **Answer to the final question (Section 5).** The smallest robust architecture is a PowerShell core without additional runtime dependencies, containing five small components: isolated collectors, target resolution, a declarative rule evaluator, an integrity-bearing evidence contract and a validation harness treated as part of the product. Distribute source code with hashes and attestation. Each component traces to a requirement (R1–R59); mature existing capabilities and unvalidated functionality are omitted.
5. **Main methodological conclusion.** Detection effectiveness cannot yet be answered: no dataset was admitted (events are not snapshots, and none provides independent ground truth of persisted state). Collection correctness, declared failures, PowerShell parity, rule conformance and export leakage can be measured. The roadmap follows this distinction.
6. **First five recommended decisions (Section 4.8):** fix the evidence contract before new rules/collectors; never allow silently empty collection; build validation infrastructure before scope expansion; omit exception text and shareable exports in V1.0; distribute source, hashes and attestation without requiring publisher signing or disabling protections.
7. **Audit limitations.** No Windows or PowerShell execution occurred in the original research; page summaries came from a smaller model; peer-review status and Brazilian LGPD compliance were not verified. Priority classifications, strong_single, correlation thresholds and the ordinal scale are uncalibrated hypotheses.

## 2. Methodology and consolidated limitations

### 2.1 Research process

| Stage | Deliverable | Method | Outputs |
|---|---|---|---|
| 1 | C: persistence map | ATT&CK v20.1 and Microsoft Learn pages | C1–C3, A1–A7, R1–R6 |
| 2 | B: tools | Tool pages and licenses | B1/B2, F1–F7, H1–H5, R7–R12 |
| 3 | A: bibliography | 22 searches; primary pages consulted for 24 works | BibTeX, CSV, R13–R22 |
| 4 | E: evidence | Contract design, synthetic rules and Python verifier | Proposed schema 0.1.0, R23–R32 |
| 5 | F and D: validation and architecture | Read-only repository review; Microsoft, SLSA, GitHub, SignPath, Neo4j, RFC 8785 and datasets | r2 proposal, verifier with 40 checks, R33–R50 |
| 6 | G and H, synthesis | Consolidation and cross-checking | This report, R51–R59, consolidated files |

### 2.2 General limitations

1. No Windows testing. Executed tests refer to Python on synthetic JSON. Windows-dependent items are test plans, not results.
2. Smaller-model page summaries (WebFetch): prices, eligibility, dates and numbers require verification on original pages before decisions.
3. IEEE, ACM and Scholar were not searched directly as bibliographic databases. Works were discovered via web search and primary pages. Peer review was not verified; this is not a systematic literature review.
4. Blocked or unread sources: arXiv 2108.10422, CyLab repository, OTRF Security-Datasets, Planalto LGPD pages, English about_Language_Modes pages and part of the PersistenceSniper wiki. Dependent items remain unverified.
5. Dataset search was limited. Failure to find a persisted-state dataset with independent ground truth is not an exhaustively established absence.
6. Architecture and roadmap recommendations are engineering judgments, without performance benchmarks, user studies or prevalence measurements.
7. LGPD was not verified; no legal conclusion is offered.

Legend: **[V]** verified in a consulted page/file; **[V-repo]** read in the repository; **[H]** hypothesis; **[T]** executed synthetic Python test. These labels are those of the original research, not new verification.

## 3. DELIVERABLE G — Technical roadmap

### 3.1 Ordering principles

1. Safety and honesty before coverage: coverage without explicit collection status creates false confidence.
2. Validation before expansion: no new mechanism or rule without collection tests and fixtures (R41, R53).
3. Low maintenance cost: prefer fewer thoroughly tested mechanisms.
4. Test-based exit criteria rather than dates (R55); no delivery deadlines proposed.
5. No effectiveness claim while F-EFF is blocked (R39).

Mechanism ordering follows Stage 1 Table C3. Its classifications are qualitative judgments [H], not measurements. V1.0, V1.1 and V2.0 are historical roadmap labels; the repository then described a 0.1 development alpha.

### 3.2 V1.0 — first stable version (smallest defensible scope)

Already present [V-repo]: Startup and Run/RunOnce collection; opt-in Scheduled Tasks through Get-ScheduledTask; optional local signature/hash verification; report 0.1.2; WPS-P001/P002 catalog with 32 adversarial fixtures; isolated command-context prototype; source comparability gate; dataset candidate register; PSScriptAnalyzer CI.

| Area | Proposed content | Rationale |
|---|---|---|
| Required mechanisms | Startup, Run/RunOnce, Scheduled Tasks, already implemented | R51; Stage 1 |
| Conditional mechanisms | Services and Winlogon only after T-COL reaches zero silent omissions for the preceding three | R51; C3 proposes Services for V1.0 and Winlogon as a low-cost candidate [H] |
| Contract | Explicit collection, target, hash and signature states; rule IDs/version; codes instead of exception text; JCS hash integrity and disclaimers. Migration unresolved (Q-D4); additional experimental output preserving 0.1.x is the lowest-risk hypothesis | R1, R24, R25, R33, R48, R59 |
| Visible failure | Detect restricted language mode, insufficient privilege and read failures as states, never empty results | R24, R43, R50 |
| Rules | Existing catalog unchanged until r2 fixtures; positive, negative and adversarial fixtures required for new rules | R14–R16, R53 |
| Output | Complete local report only; no silent overwrite; permanent warning that absence of alerts does not prove integrity | R28, R34, repository P-01–P-12 |
| Validation | Fixtures, laboratory corpus with independent oracles, invariant verifier, fault injection, standard-user VM, CLM, network capture and 5.1/7 parity | Section 3.7; R40, R41 |
| Distribution | Source code, SHA256SUMS, provenance attestation, CI actions pinned by commit; no additional runtime dependencies or instructions to disable protections | R44–R47 |
| Documentation | Claims register; README and FAQ without effectiveness promises | R39, R58 |

### 3.3 Exclusions from V1.0

| ID | Feature | Reason | Reconsideration |
|---|---|---|---|
| N1 | Numerical risk score | No labeled data or calibration (S13, S14; R23) | Admitted data and measured calibration |
| N2 | ML or anomaly models | S13, S17; R19 | V2.0+ with validated datasets |
| N3 | Malicious/clean verdict and automatic remediation | Mission; R28; Valid signature is not proof (R2) | Never as automatic output |
| N4 | External reputation, telemetry or data transfer | Autoruns -vs sends files [V] (R9); privacy gates | V2.0, opt-in and reported |
| N5 | Log/EVTX analysis and log rule engine | Existing copyleft tools cover this (R7) | Interoperate instead |
| N6 | Evidence graph / Neo4j | Repository gates blocked; license unverified (R49) | Privacy gates and licensing decision |
| N7 | GUI, local server, HTML viewer | Attack surface and escaping hostile data (Stage 5, 8.3) | V2.0 with escaping design |
| N8 | Shareable export | Residual leakage possible in reference prototype (Stage 5, 7) | V1.1 after T-EXP on actual exporter |
| N9 | Other-user hives through reg load | Possible violation of read-only requirement [H] (R4) | Validated non-writing method |
| N10 | COM hijacking, browser extensions, DLL hijacking | Complexity and false positives without baseline (C3) | V2.0 or future research |
| N11 | Script-to-exe packaging/native binary | Opacity, attack surface; no collector then required it [H] | Demonstrated collector need |
| N12 | Mandatory publisher signing, Store/MSIX | Eligibility, cost; SmartScreen trust not immediate [V] | Stable version (Q-D1) |
| N13 | Execution-policy bypass or antivirus exclusions | Policy is not a security boundary [V]; R10, R44 | Never |
| N14 | Target execution, detonation or sandboxing | Defensive, read-only mission | Never |
| N15 | Name/path-based allowlist | S09 (R14) | Signature + hash + protected path, with tests |
| N16 | Precision or recall claims | F-EFF blocked | Data and protocol |
| N17 | Automatic updates | Network and attack surface [H] | Not planned |
| N18 | Public contract replacement without migration proposal | Existing 0.1.2 contract (R59) | Accepted proposal and tests |

### 3.4 V1.1 — validated expansion

| Item | Dependency/gate |
|---|---|
| Low-complexity mechanisms with hypothesized low false positives: Winlogon, IFEO, AppInit DLLs if deferred; WMI event subscriptions, PowerShell profile, ServiceDll | T-COL zero omissions by mechanism; declared privilege (R50) |
| Command context integrated into scanner | Issue #12 review; r2 fixtures; Q-F7 |
| r2 rules: families and interpreter-name masking | Positive, negative and adversarial fixtures; remain hypotheses |
| Snapshot diff with indeterminate class | R31; existing comparability gate |
| Standard/strict shareable exports | T-EXP on actual exporter; uniqueness analysis |
| CSV output and ATT&CK mapping by mechanism | R56 |
| Assess Velociraptor artifact | R56; licensing confirmation |
| Assess signing (SignPath or OV) | Published stable version (Q-D1) |

### 3.5 V2.0 — dependent on data, policy or research

| Item | Condition |
|---|---|
| Baseline and allowlist by signature, hash and protected path | Admitted benign-environment dataset (R14) |
| COM hijacking and browser extensions | Baseline and per-browser parser |
| Opt-in external reputation recorded in report | Explicit consent, privacy review, R9 |
| Other-user hives | Validated read-only method |
| Priority calibration | Labeled data, sampling protocol, confidence intervals (Stage 5, 5.5) |
| Local viewer | Escaping design and content policy |
| CASE/SARIF mapping | Demonstrated use case (R20; SARIF 2.1.0 OASIS standard dated March 27, 2020 [V]) |
| Native .NET helper | Collector demonstrably infeasible in PowerShell |

### 3.6 Future research (no delivery commitment)

DLL hijacking detection, execution chains and artifact relationships, behavioral models, effectiveness benchmark with independent ground truth, dead-box analysis and a collective graph containing real data (then blocked by repository decision).

### 3.7 Version exit gates (no dates)

| Gate | V1.0 | V1.1 | V2.0 |
|---|---|---|---|
| T-SCH: schema/invariants including mandatory integrity | Required | Required | Required |
| T-JSON: JSON conformance/canonicalization | Required | Required | Required |
| T-PS: 5.1/7 parity | Required | Required | Required |
| T-COL: zero silent omissions in laboratory corpus, with statistical caveat | Required | Required | Required |
| T-FAIL: declared partial failures | Required | Required | Required |
| T-PRIV: standard/elevated user | Required | Required | Required |
| T-CLM: controlled failure in restricted mode | Required | Required | Required |
| T-NET: no tool-initiated traffic | Required | Required | Required |
| T-ROB: hostile input and bounds | Required | Required | Required |
| T-HEU: 100% fixtures | Required | Required | Required |
| T-EXP: export leakage, actual exporter | N/A | Required | Required |
| Reviewed claims register and verified licenses | Required | Required | Required |
| T-EFF: effectiveness, only if claimed | Blocked: no claim | Blocked | Conditional |

These are proposed requirements, not completed tests.

## 4. DELIVERABLE H — Research Decision Memo

**To:** WinPersistScope maintainer. **From:** AI-assisted research, for audit. **Date:** November 7, 2026. **Status:** Recommendations for evaluation; none implemented by the original research.

### 4.1 Existing landscape

| Category | Existing tools/evidence | Observation |
|---|---|---|
| Snapshot inventory | Autoruns/Autorunsc, PersistenceSniper, Trawler, CimSweep, osquery | Autoruns mature reference, v14.3 June 2026, CSV/XML, signatures and hashes [V] |
| Remote forensic collection | Velociraptor (PersistenceSniper/Trawler artifacts), KAPE | KAPE proprietary EULA [V] |
| Continuous telemetry | Sysmon, Wazuh | Outside static-state scope |
| Log analysis and rules | Sigma, Chainsaw, Hayabusa, LOLBAS | Original review describes copyleft/event-oriented ecosystem |
| Literature | 24 selected works, ten preprints | ASIACCS 2026 SoK is closest reference; Stage 3 |
| Project | Development scanner 0.1.2, experimental rules, fixtures, CI | [V-repo]; CI outcome not checked by original researcher |

### 4.2 Legitimate reuse candidates (subject to file-level license review)

| Source | Potential reuse | Caveat |
|---|---|---|
| ATT&CK IDs/names | Reference and mapping | Terms not read |
| Trawler (MIT) | Ideas and potentially attributed code | Read license and individual files (R57) |
| Sigma (DRL 1.1) | Potential rules | Reuse terms and MIT compatibility not analyzed |
| RFC 8785, JSON Schema, SLSA | Specifications | Own implementation or verified-license library |
| Windows/PowerShell | Documented APIs | — |

Original conservative recommendation: do not reuse code or lists from proprietary Autoruns, Sysmon or KAPE; Chainsaw (GPL-3.0), Hayabusa (AGPLv3), Wazuh (GPLv2/AGPL), LOLBAS (GPL-3.0), PersistenceSniper (MIT + Commons Clause commercial restriction), or CimSweep (inconsistent licensing). This is a hypothesis based on consulted licenses, not legal advice. EVTX-ATTACK-SAMPLES is GPL-3.0 [V].

### 4.3 Remaining gaps

| ID | Gap | Nature |
|---|---|---|
| L1 | Consulted tool pages do not document versioned evidence contracts, explicit collection states or observation/indicator separation | Absence in reviewed pages; actual output not inspected |
| L2 | Strict read-only and non-admin operation; Trawler requires admin and loads hives in dead-box mode [V] | Live behavior and other tools unverified; H2/H3 |
| L3 | No admitted persisted-state dataset with independent ground truth | Search not exhaustive |
| L4 | No measured benign-environment false-positive rates for reviewed tools | Literature/project gap |
| L5 | Get-ScheduledTask coverage limits, security descriptors and TaskPath | [V]/[H], R3, Stage 1 |
| L6 | ConstrainedLanguage and standard-user behavior unknown | O3/O10 hypotheses |
| L7 | No usability or demand study | H5/H6 |

### 4.4 Defensible value proposition (conditional and falsifiable)

An MIT-licensed read-only tool that declares what was and was not examined, separates observations from indicators, emits auditable, reproducible, canonically serialized evidence, works without administrator privileges where possible, and offers concise Portuguese explanations (historical language objective).

| Hypothesis | Falsification test |
|---|---|
| H1: Evidence contract is distinctive | Actual Autorunsc/Trawler outputs demonstrate equivalent fields |
| H2: Strict read-only operation | Monitoring shows competitors also perform no writes |
| H3: Non-admin operation | Non-admin coverage is too small to be useful |
| H4: Observation/indicator separation | Equivalent format already exists |
| H5: Low friction | Nontechnical-user study shows Autoruns already satisfies the need |
| H6: Portuguese-speaking community | Demand study shows no demand |

If H1–H4 are falsified, educational/research value remains legitimate, but superiority to Autoruns cannot be claimed. The central question of why use this tool instead of Autoruns remains conditional.

### 4.5 Recommended architecture

See Section 5: PowerShell core with no additional runtime dependencies, five components, validation harness as part of the product, and source distribution with hashes and attestation.

### 4.6 Main risks

| ID | Risk | Type | Mitigation |
|---|---|---|---|
| K1 | False reassurance from an empty report | Security/product | no_indicators_incomplete, disclaimers, permanent warning (R24, R28) |
| K2 | Silent failure from restricted mode, privilege or swallowed exception | Technical | Explicit states; T-CLM, T-PRIV, T-FAIL (R43) |
| K3 | Leakage through reports/errors | Privacy | Codes instead of text; no V1.0 shareable export (R34, R48) |
| K4 | Effectiveness claim without data | Credibility | Claims register (R39, R58) |
| K5 | Evasive heuristics and benign false positives | Detection | Families, ordinal scale, benign explanations; hypothesis (R14–R16) |
| K6 | License incompatibility | Legal | R8, R57 |
| K7 | Duplicating mature tools | Strategic | Narrow scope and interoperability (R7, R56) |
| K8 | Tool attack surface: hostile input, regex, terminal, PowerShell profile | Security | Stage 5 S1–S10; T-ROB |
| K9 | CI/distribution supply chain | Security | Commit pinning and attestation (R46, R47) |
| K10 | Contract change breaks consumers | Compatibility | R59 |
| K11 | Single-maintainer workload | Organizational | Minimal scope, automated gates |
| K12 | Future graph privacy: linkability, poisoning, transfer | Privacy | Blocked by decision (R49) |

### 4.7 Hypotheses still requiring tests

See Section 7. Highest-impact items: O3 (silent restricted-mode failure), O10 (elevated CI runner), H1–H5 (differentiation), canonical validated JSON on PowerShell 5.1 (Q-E1/Q-F6) and laboratory corpus usefulness as a proxy for real collection (Q-F2).

### 4.8 First five recommended engineering decisions

| ID | Decision and recommendation | Alternatives | Evidence | Completion condition |
|---|---|---|---|---|
| 1 | Fix evidence contract before rules/collectors; assess r2 explicit states, rule IDs, codes and mandatory integrity. Decide migration (Q-D4); additional experimental output retaining 0.1.x is lowest-risk [H]. Keep WPS-P001/P002 unchanged until r2 fixtures exist | Additive 0.1.x evolution or major version with converter | R1, R24, R25, R33, R59; Stage 4 independent review | Written migration proposal; T-SCH/T-JSON pass on 5.1/7 |
| 2 | Never silently empty: detect language mode, privilege and read errors; emit collector states; separate SignatureStatus meanings and remove exception text | Defer until coverage expands | Stage 5 O1–O3; P7 | T-CLM/T-PRIV/T-FAIL without silent omission |
| 3 | Build validation infrastructure first: benign seeded lab corpus, at least two independent oracles, silent-omission metric and standard-user VM; no external dataset admitted yet | Wait for public dataset | Stage 5 5.1–5.7; S13; admission criterion | F-COL report with confidence intervals and limitations |
| 4 | Conservative output: complete local report only in V1.0, no shareable export, default overwrite refusal, permanent warning; shareable profiles only after actual-exporter T-EXP in V1.1 | Strict export in V1.0 | Stage 5 Section 7; P-01–P-12 threat model | T-EXP passes; naïve exporter still detected |
| 5 | Minimal honest distribution: source, SHA256SUMS, attestation, commit-pinned CI, no additional runtime dependencies; verify provenance before trusting downloaded files; no execution-policy bypass; decide signing after stable release | OV signing now or module gallery | Microsoft signing/SmartScreen/policy, SLSA, GitHub attestations [V] | Clean-machine verification and reviewed installation guide |

## 5. Answer to the final research question

> What is the smallest technically robust architecture that would make WinPersistScope a safe, explainable, reproducible, extensible and genuinely useful open-source Windows persistence investigation tool, without unnecessarily duplicating established projects?

### 5.1 Short answer

A PowerShell 5.1/7 core without additional runtime dependencies, five small components and a stable evidence contract, distributed as source with verifiable provenance. It is minimal because each component traces to documented requirements and omits mature existing functionality (log analysis, copied rules, EDR) and unvalidated capabilities (scores, ML, reputation, graph).

### 5.2 Five components

| ID | Component | Function | Requirements |
|---|---|---|---|
| P1 | Isolated read-only collectors | One per mechanism; raw observations + states completed, completed_with_gaps, failed, skipped, not_applicable; error codes; declared privilege | R3, R4, R5, R11, R24, R43, R50 |
| P2 | Target resolution and command context | Explicit resolution state; host identified by name only and marked unverified; optional local signature/hash checks with separate states; no network | R1, R2, R9, R25, R37 |
| P3 | Versioned declarative rule evaluator | JSON rules with version, mechanisms, checks, rationale, limits, benign explanations and tests; ordinal correlation across independent families (uncalibrated hypothesis); explicit inconclusive result | R14–R17, R23, R26, R27, R53 |
| P4 | Canonical evidence contract | Versioned JSON, provenance, ruleset hash, coverage, mandatory disclaimers, JCS/SHA-256 integrity, stable IDs and diff fingerprint | R20, R29, R33, R36, R54, R59 |
| P5 | Validation harness as product component | Fixtures, laboratory corpus, independent oracles, invariant verifier, fault injection, 5.1/7 parity and network capture | R18, R22, R40, R41, R53, R54 |

Deferred outer layers: export profiles and diff (V1.1); viewer, opt-in reputation and graph (V2.0 or later). Distribution: source, SHA256SUMS and attestation; no publisher signing for now (R45–R47).

### 5.3 How the architecture addresses each quality

| Quality | Proposed mechanism | Not yet proven |
|---|---|---|
| Safe | Read-only, no network by default, no target execution, hostile-input treatment, size/time bounds, visible failure | T-NET, T-ROB, T-CLM are plans |
| Explainable | Findings list indicators, family, rationale, limits and benign explanations; no verdict vocabulary | Explanation quality (R21) |
| Reproducible | Canonical JSON, tool/rule versions, ruleset hash, full-report reevaluation | PowerShell 5.1 canonical generation |
| Extensible | Collector contract, versioned data rules/tests, provenance and versioning for future graph | Actual extensibility when adding second/third collectors |
| Useful to community | Coverage/gaps, non-admin where possible, JSON/CSV interoperability, Portuguese explanations | Demand/usability (H5/H6) |
| Nonduplicative | No log engine, copied copyleft rules or Autoruns replacement | Comparative experiments with Autorunsc, Trawler, PersistenceSniper (R12) |

### 5.4 Why minimal does not mean too small

Removing any component breaks a requirement: P1 supplies visible failure; P2 distinguishes unverified from invalid; P3 supplies explanations/versioning; P4 supplies reproducibility and stable boundaries; P5 establishes whether the others work. The repository already separates collection, heuristics and effectiveness.

### 5.5 Limits and falsification

The answer derives from requirements and documentation, not Windows experiments. It could be falsified if Autorunsc plus CSV diff provides equivalent utility and users do not value the contract; if restricted language or standard-user execution prevents useful collection; or if PowerShell 5.1 cannot reliably generate canonical JSON, requiring a native helper (Stage 5 alternative G). Minimal is not sufficient for detection: the architecture aims at correct, declared and auditable collection, not proven detection capability.

## 6. Consolidated traceability matrix

The original companion CSV contains 59 requirements: requirement → evidence → recommended decision → risk → validation test, plus origin stage. The thematic summary is retained here.

| Theme | IDs | Central decision |
|---|---|---|
| Collection/signature states | R1, R2, R24, R25, R36, R43, R50 | Explicit states; never silently empty; Valid does not reduce risk |
| Mechanism coverage | R3, R4, R5, R6, R51 | Declare gaps; minimal scope; recheck ATT&CK IDs |
| Scope/differentiation | R7, R8, R12, R52, R56, R57 | Avoid duplication; interoperate; verify licenses |
| Heuristics/priorities | R13–R17, R23, R26, R37, R38, R53 | Families, ordinal scale, no ML/score, labeled hypotheses |
| Validation/data | R18, R19, R22, R39–R42, R54, R55, R58 | Laboratory corpus, silent omission, no effectiveness claim |
| Evidence/integrity | R20, R21, R27–R29, R33, R35, R59 | Canonical contract, integrity, compatibility |
| Privacy/export | R30, R31, R34, R48, R49 | Redaction only on export; codes; graph blocked in historical scope |
| Distribution/execution | R9, R10, R44–R47 | No bypass; provenance; signing deferred |

Audit note: the original evidence column combines verified sources and engineering judgment. [H] rows are not literature-backed findings.

## 7. Consolidated unverified hypotheses

| ID | Hypothesis | Origin | Test |
|---|---|---|---|
| HY1 | H1–H5 differentiation: contract, read-only, non-admin, separation, low friction | Stage 2 | Lab comparison and usability |
| HY2 | DriveInfo fails in ConstrainedLanguage and catch produces silent output | Stage 5 O3 | Windows T-CLM |
| HY3 | GitHub Actions runner is administrative, preventing standard-user tests | Stage 5 O10 | Verify |
| HY4 | UTF8 encoding differs between 5.1/7 (BOM) | Stage 5 O4 | T-PS |
| HY5 | Get-FileHash returns uppercase; contract requires lowercase | Stage 5 O6 | Test |
| HY6 | Lazy regex quantifier suffers backtracking | Stage 5 O11 | T-ROB |
| HY7 | Test-Json supports used Draft 2020-12 features | Stage 5 Q-F6 | PowerShell 7.4+ |
| HY8 | PowerShell JCS canonicalizer feasible and RFC-vector conformant | Stages 4/5 | T-JSON |
| HY9 | SmartScreen applies to .ps1 | Stage 5 Q-D2 | Clean machine |
| HY10 | Laboratory corpus useful proxy for real collection | Stage 5 Q-F2 | Real-environment comparison |
| HY11 | strong_single for Winlogon Shell, correlation thresholds and ordinal scale | Stages 4/5 | Labeled data (blocked) |
| HY12 | Interpreter name useful despite trivial renaming | Stage 5 | r2 fixtures; Q-F7 |
| HY13 | Catalog signatures, revocation and network behavior of Get-AuthenticodeSignature | Stage 1 A2; Stage 5 O7 | T-NET/T-COL |
| HY14 | Get-ScheduledTask scope without TaskPath; hidden tasks | Stage 1 | Lab VM |
| HY15 | PowerShell profile runs before scanner; NoProfile sufficient | Stage 1 A7/R5 | Harmless test profile |
| HY16 | Reading other-user hives without reg load | Stage 1 A5b | Test |

## 8. Source conflicts and corrections made during research

| ID | Conflict | Status |
|---|---|---|
| C1 | PersistenceSniper: 60 techniques on project page versus 38 in SoK Table 1 | Stage 3; unresolved |
| C2 | Microsoft about_Execution_Policies inconsistent on undefined client defaults: RemoteSigned versus Restricted | Stage 5; unresolved |
| C3 | SoK artifact repository URL: SokWindows-Malware-Persistence versus Sok-Windows-Malware-Persistence | Neither could be read; one may be wrong; verify before use (Q-S1) |
| C4 | Neo4j licensing page described Community GPLv3 and developer offerings generally for internal nonproduction use, without naming Enterprise license | Shared/production license unverified |
| C5 | WPS-P002 matches -enc in any command; proposed WPS-CMD-001 requires interpreter name | Sensitivity/specificity trade-off unmeasured |

Corrections disclosed by the original researcher:

1. Stage 3 composition corrected from three journals/nine preprints and 19 of 24 since 2020 to nine conference works, two journal works, ten preprints, three documents and 18 of 24 since 2020.
2. Weak-source statement softened to not used as the sole basis for decisions; unverified edition ordinals removed from BibTeX.
3. Stage 4 hash/signature fields moved from file (null for unresolved targets) to target, retaining reasons for not verified.
4. Stage 5 negative verifier mutations were initially caught by the hash alone; resealed mutations were used to require the specific invariant.
5. Blocked ATT&CK pages and preprint in Stages 1/3 were not bypassed; gaps documented.

## 9. Consolidated open questions

| Group | Questions |
|---|---|
| Mechanisms/collection | Get-ScheduledTask without TaskPath; revocation/catalog/timestamp behavior of Get-AuthenticodeSignature; other-user hives without reg load; whether T1574.002 merged into T1574.001; actual privilege by artifact; Wow6432Node and duplication; WMI classes (Stage 1 Q1–Q7) |
| Tools/licenses | Exact Velociraptor license; Sigma DRL 1.1 reuse; KAPE licensing tiers; osquery persistence tables; Trawler release/live mode; PersistenceSniper output/privileges; Autoruns admin requirement, CSV format and comparison; unread PyrsistenceSniper/PersistenceHunter (Stage 2) |
| Literature | Unread arXiv 2108.10422; prevalence by technique; SoK artifact license; living-off-the-land and behavioral detection gaps (Stage 3) |
| Contract/rules | JCS on PowerShell 5.1 (Q-E1); report signing (Q-E2); user-inclusive IDs/export linkability (Q-E3/Q-D3); writable prefixes (Q-E4); real-world strong_single (Q-E5); EncodedCommand variants (Q-E6); renamed-interpreter policy (Q-F7) |
| Validation | Public persisted-state dataset with independent truth (Q-F1); real-technique coverage beyond corpus (Q-F2); CI runner privileges (Q-F3); restricted DriveInfo (Q-F4); BOM parity (Q-F5); Test-Json 2020-12 (Q-F6); supported Windows builds (Q-D6) |
| Distribution | What to sign, service and timing (Q-D1); SmartScreen/.ps1 (Q-D2); contract migration (Q-D4); module gallery (Q-D7) |
| Privacy/graph | Neo4j shared-use license (Q-D5); LGPD (Q-E7); roles, legal basis, retention and transfer (repository gates) |
| New | Correct SoK artifact repository URL (Q-S1/C3) |

## 10. Auditor guide — suggested priority checks

1. Recheck Microsoft signing/SmartScreen prices, eligibility and dates, and Neo4j licensing, originally summarized by a smaller model.
2. Reopen high-impact [V] primary pages: SignatureStatus, about_Execution_Policies, about_Language_Modes, SLSA, GitHub attestations and SignPath.
3. Run the original verificar_exemplo_r2.py and verificar_exemplo.py with Python 3/jsonschema in the research archive; inspect negative tests to ensure each mutation triggers its expected invariant.
4. Test HY2–HY9 on Windows; these were considered low-cost and decisive.
5. Ensure priorities and strong_single remain labeled hypotheses, including in subsequent README material.
6. Inspect real Autorunsc/Trawler outputs against the contract (L1/H1).
7. Verify the original counts: 24 works, 40 checks, 59 requirements, 84 references.

These are historical audit recommendations, not tasks executed by the English translation.

## 11. Sources

Complete historical bibliography, with URLs and consultation dates: [references.bib](references.bib). The original companion bibliography CSV remains outside this edition.

- Project state: [Lukskywalkerman/WinPersistScope](https://github.com/Lukskywalkerman/WinPersistScope), main af36f4c and feature/initial-readonly-scanner 36283d7, local file review.
- Stages 1–5 and Stage 3 sources S01–S24, including ASIACCS 2026 SoK, S08–S10, S13, S17, S19–S24.
- Microsoft Learn: Code signing options, SmartScreen reputation, about_Execution_Policies, about_Language_Modes, Get-AuthenticodeSignature, Test-Json, ConvertTo-Json.
- SLSA v1.0, GitHub artifact attestations, SignPath terms, RFC 8785, Neo4j licensing.
- Blocked/unread sources: arXiv 2108.10422, CyLab repository, OTRF Security-Datasets, LGPD (Planalto/gov.br), and both spellings of the SoK artifact repository.

The bibliography contains 24 selected works/documents and 60 technical references, not 84 peer-reviewed articles. Historical source claims, dates, licenses and unresolved conflicts are preserved without new verification.

Historical Stage 3 review retained in [repository history](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/4b143258904b5ac474f27b50f15d1d03122f8b87d91e945fc5134b1101994cc6/docs/research/literature/etapa-03-revisao-bibliografica.md).
