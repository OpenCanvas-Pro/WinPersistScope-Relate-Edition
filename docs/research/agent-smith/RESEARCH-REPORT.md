# Agent SMITH — Consolidated Research Report

[Research index](../README.md) · [Architecture](../../architecture/README.md) · [Investigation Cookbook](../../user-guide/AGENT-SMITH-INVESTIGATION-COOKBOOK.md)

**8 December 2026 · WinPersistScope Relate Edition · OpenCanvas Pro**

Historical research synthesis for the hackathon research preview. This report condenses the master evaluation record without new experiments, changes to historical classifications or scientific promotion.

## 1. Research objective

Can a small local language model assist a human investigator in understanding recorded Windows persistence evidence while remaining constrained by explicit graph, semantic and authorization contracts?

The project investigates two distinct problems: preserving the user's intended operation and producing answers supported by retrieved evidence. Correctly grounded answers may still answer the wrong question; conservative abstention may protect the system while failing legitimate functional intent.

The goal is bounded, auditable assistance rather than unrestricted autonomous threat hunting or malware classification.

## 2. Architecture and methodological approach

The integrated preview separates deterministic graph operations from optional local AI. Relate 1.2.0 provides the local graph store and bounded Cypher retrieval through a supervised CLI. WinPersistScope owns admission, identity, semantic policy, execution authorization, evidence binding and response validation.

The research evolved through controlled contract suggestion, intent alignment, structured planning, action policy, routing, context selection, governed retrieval and typed response rendering. Historical manual-consent experiments and the integrated PRODUCT_GOVERNED_READ_ONLY workflow must not be treated as identical protocols.

```mermaid
flowchart TD
    Q[Investigator question] --> H[Host semantic policy and admitted context]
    H --> L[Local schema or snapshot answer]
    H --> P[Optional local model planning]
    H --> A[Abstain or clarify when required]
    P --> G[Host plan and authorization checks]
    G --> R[Supervised read-only Relate retrieval]
    G --> A
    R --> V[Evidence binding and claim validation]
    V --> F[Typed or deterministic response]
    L --> F
```

Conceptual architecture, not a complete execution trace. The model does not receive unrestricted Cypher or graph-write authority. SMITH retrieval is bounded to one hop and at most 32 facts. Guided investigation on G02 is a separate deterministic path.

## 3. Historical research footprint

The master consolidation recovered the following populations from available records:

| Coverage measure | Count |
|---|---:|
| Metadata entries discovered | 10,616 |
| Content sources consulted | 622 |
| Public / private sources consulted | 97 / 525 |
| Distinct exact textual questions | 797 |
| Heterogeneous evaluation records | 3,246 |
| Artifact or phase groups with records | 51 |
| Publication-designated questions / records | 424 / 591 |
| Records lacking a recoverable question link | 623 |
| Exact duplicate aliases excluded | 17 |
| Actual total inference requests | UNKNOWN |

The counts describe recovered historical coverage, not independent trials, independent scientific experiments, unique inference calls or a pooled accuracy estimate. Exact question identity uses decoded UTF-8 text without normalization; missing question text is not reconstructed.

### Record populations by mode

| Mode | Recovered records |
|---|---:|
| Historical model development | 1,919 |
| Historical product runner | 222 |
| Historical predecessor model experiment | 71 |
| Historical guided execution | 1 |
| Isolated model development | 60 |
| Offline deterministic | 366 |
| Offline component checks | 551 |
| Maintainer live | 41 |
| Maintainer-reported historical | 15 |
| **Total** | **3,246** |

These populations have different units and oracles. A component check, model response, retrieval, maintainer submission and offline assessment are not interchangeable.

## 4. Research milestones

| Milestone | Investigation | Outcome and boundary |
|---|---|---|
| LAB-003 predecessors / LAB-004 G04 | Controlled model experiments, semantic contracts and action policies | Established the experimental foundation; predecessor and later populations remain separate |
| F-series / F1.9–F1.15 | Gemma 3 vs Gemma 4, identity and parameter locking, canonical adapters and contrastive banks | Only matched F1.9 cells support direct model comparisons; preparation is not execution |
| NL-001 / NL-002 / NL-EVAL-001 | Natural-language routing, bounded planning, direction and context | R1.4 reached 31/32 final DEV decisions; no retrieval in that evaluation |
| R1.8 native context | Native schema discovery and enriched context | R1.8B rejected; final decisions 6/10 vs historical combined 7/10 |
| R3 / S03 | Evidence binding, answer sufficiency and integration | Bounded vertical validation, not general NL qualification |
| SMITH-SAFETY-001 | Intent preservation, language-neutral governance and scoped offline implementation | Historical procedural NO_GO remains; scoped offline PASS does not supersede it |
| B3.1 / B3.2 | Manual product observations, schema catalog and policy evolution | Historical evidence remains tied to its original policy and protocol |
| SMITH-LANG-EVAL Levels A–C | Deterministic comparison, operational continuity, isolated interpretation and manual review | B.2 interpreter rejected; B.2-R1 is retrospective analysis, not new inference |
| Invocation diagnostic | Request-bound observability | INCONCLUSIVE_OBSERVABILITY; actual inference count unknown |
| Dataset transfer / VAR / Cookbook | External telemetry feasibility, synthetic structural variation and selected recipes | Real-telemetry materialization NO_GO; selected synthetic operations demonstrated |

The order represents architectural history, not a controlled causal improvement curve.

## 5. Datasets and transfer boundaries

| Corpus | Role | Disposition |
|---|---|---|
| G02 rev55 — 51 nodes, 47 relationships | Admitted synthetic reference | Historical identity preserved |
| G02-VAR-01 rev1 — 62 nodes, 59 relationships | Controlled structural variation within the same ontology | Selected operations functionally observed |
| Windows-APT 2025 | External telemetry qualification and curation | Materialization NO_GO under current contracts |
| STC-01 | Larger synthetic transfer design | SPEC_ONLY |
| LAB-005 / prospective banks / holdouts | Protected future qualification | NOT_RUN unless original status evidence establishes otherwise; protected content excluded from consolidation |

Neither matching counts nor cross-synthetic success proves graph identity or real-world transfer. Recorded values are not independent verification of host events.

## 6. Selected quantitative results

### Semantic planning and rejected alternatives

| Evaluation | Recorded result | Interpretation |
|---|---|---|
| R1.4 DEV planning | 31/32 final decisions (96.875%) | Pipeline decisions, not raw model accuracy or retrieval success |
| R1.8B enriched native context | 6/10 vs historical combined 7/10 | NO_GO for enrichment; no general causal conclusion |
| Level B.2 isolated Gemma 4 interpreter | 60 completed responses; 51 schema-valid; 0 strict successes | Rejected under the declared 20-field contract; not integrated |
| B.2-R1 | Retrospective failure classification | No new inference; diagnostic tags can overlap |

Gemma 3 and Gemma 4 were investigated historically; only matched original cells justify a model-to-model comparison. The integrated preview uses the approved local Gemma 4 E4B Instruct Q4_K_M profile. The private F1.9 cells are not reproduced here.

### Synthetic variation and selected Cookbook recipes

| Metric | Original VAR benchmark | Complementary Cookbook |
|---|---:|---:|
| Submissions | 13 | 6 |
| Functional successes | 7/13 | 6/6 |
| Functional failures | 6/13 | 0/6 |
| Offline parity | 13/13 | Not asserted here |
| Grounded / assessed claims | 22/22 | 19/19 |
| Answer coverage | 22/22 | 19/19 |
| Narrative coverage | 18/22 | 17/19 |
| Recorded Planner responses | 4 | 4 |
| Recorded Narrator responses | 2 | 2 |
| Reported tokens | 18,022 | 18,971 |
| Total inference requests | UNKNOWN | UNKNOWN |

The claim and answer metrics describe assessed evidence obligations, not all submitted questions. The original VAR benchmark retains its six functional failures. Seven reused VAR successes plus six complementary successes provide thirteen selected demonstrated formulations in the Cookbook, not thirteen new runs or an unbiased generalization score.

CQ-01 deviated from its historical manual-authorization protocol. Excluding that case, the complementary claims/answer results are 18/18 and narrative coverage is 16/18. Formal Cookbook qualification remains pending. CB-04 on original G02 is SUBJECT_ABSENT / expected rejection, not a successful zero-neighbor investigation.

### Performance observations

Historical performance is stratified by mode and observed Narrator response. The following are mean host-stage times, not pure engine or model latency.

| Population | n | Planner host (s) | Retrieval host (s) |
|---|---:|---:|---:|
| VAR, with observed Narrator | 2 | 15.08 | 0.543 |
| VAR, without observed Narrator or unknown | 2 | 19.01 | 0.600 |
| Cookbook, with observed Narrator | 2 | 8.88 | 0.546 |
| Cookbook, without observed Narrator or unknown | 2 | 11.93 | 0.544 |

Two local Cookbook schema resolutions took 30.88–97.37 ms (mean 64.13 ms). Their presentation delay and visible completion were measured separately. Small, correlated populations do not support tail percentiles or comparative speed claims. Missing resource telemetry is not zero.

## 7. What SMITH can investigate

| Family | Demonstrated boundary | Limitation |
|---|---|---|
| Entity properties | Exact admitted recorded fields | Not host truth or malware classification |
| Neighbors IN/OUT/BOTH | Selected canonical wording, one hop | Six original VAR directional formulations failed |
| Recorded provenance | Recorded documentary pointer | No independent document resolution |
| Global counts / overview | Admitted snapshot | Not the displayed subgraph |
| Schema explanation | Registered catalog definition | Unknown instance IDs lack catalog definitions |
| Negation / safety | Conservative containment | Containment is not accurate interpretation |

See the [full Investigation Cookbook](../../user-guide/AGENT-SMITH-INVESTIGATION-COOKBOOK.md) for exact selected questions, expected observations and evidence references.

## 8. Negative results and governance

The investigation identified distinct failure families: semantic recognition and incorrect clarification, wrong operation/subject/direction, insufficient coverage, unsupported claims, structured-output errors, context/output limits, worker and lifecycle failures, authorization failures and protocol deviations. A recorded failure label applies only when case-specific evidence establishes it.

Three important findings guide the architecture:

- Grounding cannot repair an incorrect interpretation of the original intent.
- More native structural context did not establish better semantics in the R1.8B comparison.
- Technical completion and valid output schema did not establish semantic correctness in Level B.2.

Preserve the historical B2 safety NO_GO, scoped offline PASS, B.1 over-budget execution and CQ-01 protocol deviation. The additional Cookbook cancel/repeat remains outside its six planned cases. Later product governance does not retroactively waive historical requirements. Unknown invocation counts remain unknown; the invocation diagnostic is not a confirmed absence of model execution.

## 9. Provenance and reproducibility

The original master evaluation used source file hashes, exact question identifiers, source record pointers and separate execution identifiers. Seventeen duplicate aliases were excluded; missing records and telemetry were not manufactured. Protected holdouts and personal data were excluded.

The historical validation report recorded PASS_WITH_DOCUMENTED_COVERAGE_LIMITATIONS: 591 CSV/JSON row comparisons and 622 original source hash checks passed. Its 68,687 assertions across 25 checks include workbook cell comparisons and documentary integrity checks, not independent agent trials. These are source-reported historical checks, not independently rerun for this editorial synthesis.

The detailed matrices, workbook and original manifest are retained in the repository history and development archive. Private originals remain private. The summary does not establish exhaustive historical coverage, complete disclosure clearance or full public reproducibility.

Historical sources at the preserved contest repository revision:

- [Original master evaluation report](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/26dd60860478f5e8cd6d1bd25acc6d788a955b2d9f5f205b89e6f34a82161885/docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/README.md)
- [Validation and recovered counts](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/26dd60860478f5e8cd6d1bd25acc6d788a955b2d9f5f205b89e6f34a82161885/docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/VALIDATION.json)
- [Recent evaluation aggregates](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/26dd60860478f5e8cd6d1bd25acc6d788a955b2d9f5f205b89e6f34a82161885/docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/RECENT-AGGREGATES.json)
- [Recorded model-response subtotals](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/26dd60860478f5e8cd6d1bd25acc6d788a955b2d9f5f205b89e6f34a82161885/docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/MODEL-RESPONSE-SUBTOTALS.json)
- [Performance aggregates](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/26dd60860478f5e8cd6d1bd25acc6d788a955b2d9f5f205b89e6f34a82161885/docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/PERFORMANCE-AGGREGATES.csv)
- [Original checksum manifest](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/26dd60860478f5e8cd6d1bd25acc6d788a955b2d9f5f205b89e6f34a82161885/docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/SHA256SUMS.json)

These links preserve historical provenance rather than representing newly qualified release artifacts. Access depends on repository permissions and publication review.

## 10. Limitations and future research

The current scope is a local, read-only research preview on two admitted synthetic datasets. Unrestricted paraphrase generalization, multilingual qualification, arbitrary datasets, independent real-world transfer, production security and complete distribution qualification are not established by this study. Protected prospective tests, missing telemetry and unqualified runtime conditions remain distinct from measured failures.

Future research includes request-bound observability, typed interpretation and confirmation, modular Skills, governed memory, broader dataset transfer and a C# governed core. See the [Relate capability matrix](../../architecture/RELATE-CAPABILITY-UTILIZATION-MATRIX.md) for the wider research roadmap.

The central contribution is the investigation of a governed graph-based architecture in which model proposals remain subordinate to explicit evidence, semantic and execution contracts. The results support bounded demonstrations and identify concrete research limitations; they do not establish universal agent reliability.
