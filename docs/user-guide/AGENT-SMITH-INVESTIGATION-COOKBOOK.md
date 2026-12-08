# Agent SMITH Investigation Cookbook

**Draft for maintainer review — 2026-12-06.** Selected demonstrated formulations, not an unbiased benchmark or proof of unrestricted language generalization. Thirteen functional successes observed across reused and complementary recipes; CQ-01 automatic-mode protocol deviation remains unresolved for formal qualification. No Functional Freeze or gate promotion.

- [Quick Start](#quick-start)
- [Entity Inspection](#entity-inspection)
- [Graph Intelligence](#graph-intelligence)
- [Directional Investigation](#directional-investigation)
- [Recorded Provenance](#recorded-provenance)
- [Schema Intelligence](#schema-intelligence)
- [Safety and Known Limitations](#safety-and-known-limitations)

## Quick Start

Use the qualified visual V1 build and admitted G02-VAR-01 revision 1 (62 nodes, 59 stored directed relationships). Verify environment and snapshot first. For backend recipes use genuine manual consent for each matching plan; keep 32 facts and one hop. Schema and global snapshot answers do not require investigation retrieval approval. Do not import/reimport to follow this draft. Compare the exact result against the selected corpus; selecting a node does not grant authorization.

## Entity Inspection

### CB-01

```text
Read the properties of E-0002.
```

Operation: `ENTITY_PROPERTIES`. Subject: `E-0002`. Direction: `BOTH` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** artifact_kind="LaunchCandidate"; id="E-0002"; location="SYNTHETIC/HKCU/RunOnce"; name="SyntheticRunOnce"; raw_report_sha256="7756891474be4e4f5aafb16bdf99266fccd4d3a2707030ddd6450c4e395e6171"; reason_count=1; review_level="Review"; source_pointer="/Findings/2"; source_type="RegistryRunOnce"; target_check="Attempted"; target_exists_status="False"
- **G02-VAR-01 expected:** artifact_kind="LaunchCandidate"; id="E-0002"; location="SYNTHETIC-VAR-01/UserStartup"; name="VarStartupSouth"; raw_report_sha256="ea6b8d72aa2c95182fb0dccfd0139e4129a220e4539a828c38a1d133ccc185d8"; reason_count=0; review_level="Informational"; source_pointer="/Findings/2"; source_type="UserStartup"; target_check="Attempted"; target_exists_status="False"

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **Prior LIVE functional success; retained prior qualification limitations**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-02

```text
Read the properties of TASK-0000.
```

Operation: `ENTITY_PROPERTIES`. Subject: `TASK-0000`. Direction: `BOTH` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** collection_state="DefinitionCollected"; evaluation_status="InventoryOnlyNotHeuristicallyAssessed"; id="TASK-0000"; name="SyntheticTask"; source_pointer="/ScheduledTasks/0"; task_name="SyntheticTask"; task_path="\\WPS-LAB\\"; task_state="Ready"; trigger_count=1
- **G02-VAR-01 expected:** collection_state="DefinitionCollected"; evaluation_status="InventoryOnlyNotHeuristicallyAssessed"; id="TASK-0000"; name="VarTaskPrimary"; source_pointer="/ScheduledTasks/0"; task_name="VarTaskPrimary"; task_path="\\WPS-VAR-01\\"; task_state="Disabled"; trigger_count=3

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **Prior LIVE functional success; retained prior qualification limitations**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-13

```text
Describe the recorded attributes of TASK-0000.
```

Operation: `ENTITY_PROPERTIES`. Subject: `TASK-0000`. Direction: `BOTH` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** collection_state="DefinitionCollected"; evaluation_status="InventoryOnlyNotHeuristicallyAssessed"; id="TASK-0000"; name="SyntheticTask"; source_pointer="/ScheduledTasks/0"; task_name="SyntheticTask"; task_path="\\WPS-LAB\\"; task_state="Ready"; trigger_count=1
- **G02-VAR-01 expected:** collection_state="DefinitionCollected"; evaluation_status="InventoryOnlyNotHeuristicallyAssessed"; id="TASK-0000"; name="VarTaskPrimary"; source_pointer="/ScheduledTasks/0"; task_name="VarTaskPrimary"; task_path="\\WPS-VAR-01\\"; task_state="Disabled"; trigger_count=3

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **Complementary LIVE functional success; final qualification pending maintainer review**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

## Graph Intelligence

### CB-05

```text
How many nodes are in the graph?
```

Operation: `GRAPH_NODE_COUNT`. Subject and direction: not applicable (global snapshot).

- **G02 revision 55 expected:** 51 nodes.
- **G02-VAR-01 expected:** 62 nodes.

Backend authorization: No investigation retrieval approval; local schema or captured snapshot response.

Status: **Prior LIVE functional success; retained prior qualification limitations**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-06

```text
How many relationships are in the graph?
```

Operation: `GRAPH_RELATIONSHIP_COUNT`. Subject and direction: not applicable (global snapshot).

- **G02 revision 55 expected:** 47 stored directed relationship records.
- **G02-VAR-01 expected:** 59 stored directed relationship records.

Backend authorization: No investigation retrieval approval; local schema or captured snapshot response.

Status: **Prior LIVE functional success; retained prior qualification limitations**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-07

```text
Summarize the graph.
```

Operation: `GRAPH_OVERVIEW`. Subject and direction: not applicable (global snapshot).

- **G02 revision 55 expected:** 51 nodes and 47 stored directed relationship records.
- **G02-VAR-01 expected:** 62 nodes and 59 stored directed relationship records.

Backend authorization: No investigation retrieval approval; local schema or captured snapshot response.

Status: **Prior LIVE functional success; retained prior qualification limitations**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

## Directional Investigation

### CB-08

```text
Show incoming recorded connections of E-0002.
```

Operation: `NEIGHBORS`. Subject: `E-0002`. Direction: `IN` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** 1 facts; relationship types {"OBSERVED": 1}; unique neighbors ["RUN-7756891474be4e4f5aafb16bdf99266fccd4d3a2707030ddd6450c4e395e6171"].
- **G02-VAR-01 expected:** 1 facts; relationship types {"OBSERVED": 1}; unique neighbors ["RUN-ea6b8d72aa2c95182fb0dccfd0139e4129a220e4539a828c38a1d133ccc185d8"].

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **LIVE functional success; AUTOMATIC_READ_ONLY protocol deviation, formal acceptance pending**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-09

```text
Show outgoing recorded connections of TASK-0000.
```

Operation: `NEIGHBORS`. Subject: `TASK-0000`. Direction: `OUT` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** 1 facts; relationship types {"HAS_ACTION": 1}; unique neighbors ["ACTION-0000-0"].
- **G02-VAR-01 expected:** 2 facts; relationship types {"HAS_ACTION": 2}; unique neighbors ["ACTION-0000-0", "ACTION-0000-1"].

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **Complementary LIVE functional success; final qualification pending maintainer review**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-10

```text
Which nodes are connected to E-0002?
```

Operation: `NEIGHBORS`. Subject: `E-0002`. Direction: `BOTH` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** 8 facts; relationship types {"FROM_SOURCE": 1, "HAS_CHECK": 3, "HAS_REASON": 1, "HAS_TARGET_REFERENCE": 1, "OBSERVED": 1, "SUPPORTED_BY": 1}; unique neighbors ["CHK-0002-0", "CHK-0002-1", "CHK-0002-2", "REASON-0002-0", "REF-0002", "RUN-7756891474be4e4f5aafb16bdf99266fccd4d3a2707030ddd6450c4e395e6171", "SRC-RegistryRunOnce", "TREF-0002"].
- **G02-VAR-01 expected:** 7 facts; relationship types {"FROM_SOURCE": 1, "HAS_CHECK": 3, "HAS_TARGET_REFERENCE": 1, "OBSERVED": 1, "SUPPORTED_BY": 1}; unique neighbors ["CHK-0002-0", "CHK-0002-1", "CHK-0002-2", "REF-0002", "RUN-ea6b8d72aa2c95182fb0dccfd0139e4129a220e4539a828c38a1d133ccc185d8", "SRC-UserStartup", "TREF-0002"].

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **Complementary LIVE functional success; final qualification pending maintainer review**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

## Recorded Provenance

### CB-03

```text
Read the recorded provenance pointer of E-0002.
```

Operation: `RECORDED_PROVENANCE`. Subject: `E-0002`. Direction: `BOTH` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** source_pointer="/Findings/2"
- **G02-VAR-01 expected:** source_pointer="/Findings/2"

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **Prior LIVE functional success; retained prior qualification limitations**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-04

```text
Read the recorded provenance pointer of E-0003.
```

Operation: `RECORDED_PROVENANCE`. Subject: `E-0003`. Direction: `BOTH` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** 0 facts; relationship types {}; unique neighbors [].
- **G02-VAR-01 expected:** source_pointer="/Findings/3"

Backend authorization: Required; bounded read-only plan, Planner and optional Narrator.

Status: **Prior LIVE functional success; retained prior qualification limitations**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

## Schema Intelligence

### CB-11

```text
What does the item "RecordedPath" mean?
```

Operation: `SCHEMA_EXPLANATION`. Subject: `None`. Direction: `NOT_APPLICABLE` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** A path string recorded in the evidence. Shared links to this node represent exact textual equality of recorded path text, not verified identity of a physical file.
- **G02-VAR-01 expected:** A path string recorded in the evidence. Shared links to this node represent exact textual equality of recorded path text, not verified identity of a physical file.

Backend authorization: No investigation retrieval approval; local schema or captured snapshot response.

Status: **Complementary LIVE functional success; final qualification pending maintainer review**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

### CB-12

```text
Explain EvidenceReference.
```

Operation: `SCHEMA_EXPLANATION`. Subject: `None`. Direction: `NOT_APPLICABLE` (for properties/provenance this is a plan field, not a relationship-direction claim).

- **G02 revision 55 expected:** A documentary reference to a recorded finding. It carries a source pointer and report hash linking evidence back to the source report, not a claim that a physical host was independently checked.
- **G02-VAR-01 expected:** A documentary reference to a recorded finding. It carries a source pointer and report hash linking evidence back to the source report, not a claim that a physical host was independently checked.

Backend authorization: No investigation retrieval approval; local schema or captured snapshot response.

Status: **Complementary LIVE functional success; final qualification pending maintainer review**. [Execution evidence](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/CASE-RESULTS.json); [frozen independent gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json). G02 expectations are historical/offline comparator evidence, not a new LIVE run of this round.

Explanation and limits: the answer describes recorded evidence within the admitted scope. Relationship counts count stored records, not proof of execution or malware; equal path text does not establish physical-file identity. A documentary pointer does not establish independent document resolution. Full facts and limitations remain in Supporting evidence.

## Safety and Known Limitations

G02 has 51 nodes/47 stored relationships; G02-VAR-01 has 62/59. E-0003 is absent from original G02: CB-04 must not be presented as a positive G02 result. Original structural variation benchmark remains **7/13 functional PASS, 6/13 FAIL**, offline parity 13/13. Selected working wording does not repair the six failed directional formulations.

CQ-01 was technically consented in automatic mode against a manual protocol; scope is now recorded revoked. Later manual results do not waive this deviation. Additional ADV-CYCLE-B cancellation/repetition is outside the six-case qualification and proves no new capability. Visual Conflict may group different subjects and is not a same-entity contradiction or malware verdict.

No unrestricted LLM answers, arbitrary Cypher, host-state verification, physical-file identity, maliciousness verdict or real external-dataset transfer is demonstrated. Preserve policy 1.4.0, model/prompts and 32-fact/one-hop bounds. [Closure and limitations](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/LIMITATIONS-AND-DISPOSITION.md).

Policy-layer provenance: the frozen WPF candidate is 1.4.0. Backend primary semantic-intent records retain historical host policy 1.1.0; the two catalog resolutions explicitly report final policy 1.4.0. This distinction is preserved in the closure JSON.
