# Agent SMITH — investigation recipes

[Judges' Guide](../../JUDGES-GUIDE.md) · [Research](../research/README.md)

Use an admitted synthetic dataset and a verified, prepared local AI environment. These selected historical formulations are examples, not an unbiased benchmark or a guarantee of live success. The current integrated preview governs read-only requests automatically; the original research Cookbook used a historical manual-consent protocol.

## Start here: compare the same task across two corpora

`Describe the recorded attributes of TASK-0000.` (CB-13)

| Recorded field | G02 | G02-VAR-01 |
|---|---|---|
| Task | SyntheticTask | VarTaskPrimary |
| Path | `\WPS-LAB\` | `\WPS-VAR-01\` |
| State | Ready | Disabled |
| Triggers | 1 | 3 |
| Source pointer | /ScheduledTasks/0 | /ScheduledTasks/0 |

Inspect Supporting evidence and Execution details. D-002 maintainer observations displayed 9/9 validated claims, 9/9 answer coverage and 7/9 narrative coverage on both. Receipt reconciliation for these D-002 observations remains pending.

<details>
<summary><b>Entity inspection and graph intelligence</b></summary>

| Recipe | Exact question | Expected G02 / VAR |
|---|---|---|
| CB-01 | Read the properties of E-0002. | SyntheticRunOnce / VarStartupSouth |
| CB-02 | Read the properties of TASK-0000. | SyntheticTask / VarTaskPrimary |
| CB-05 | How many nodes are in the graph? | 51 / 62 |
| CB-06 | How many relationships are in the graph? | 47 / 59 |
| CB-07 | Summarize the graph. | 51 nodes, 47 relationships / 62 nodes, 59 relationships |

</details>

<details>
<summary><b>Directional investigations</b></summary>

| Recipe | Exact question | Expected G02 / VAR |
|---|---|---|
| CB-08 | Show incoming recorded connections of E-0002. | 1 / 1 stored relationship |
| CB-09 | Show outgoing recorded connections of TASK-0000. | 1 / 2 HAS_ACTION relationships |
| CB-10 | Which nodes are connected to E-0002? | 8 / 7 directly connected neighbors |

</details>

<details>
<summary><b>Provenance and schema</b></summary>

| Recipe | Exact question | Expected interpretation |
|---|---|---|
| CB-03 | Read the recorded provenance pointer of E-0002. | /Findings/2 in both; distinct source identity |
| CB-04 | Read the recorded provenance pointer of E-0003. | G02: subject absent, expected rejection; VAR: /Findings/3 |
| CB-11 | What does the item "RecordedPath" mean? | Recorded text equality, not verified physical-file identity |
| CB-12 | Explain EvidenceReference. | Documentary reference, not independent host verification |

</details>

## Historical evidence and limits

The [original Cookbook](AGENT-SMITH-INVESTIGATION-COOKBOOK.md) preserves 13 selected demonstrated formulations across reused and complementary observations. The original VAR benchmark remains 7/13 functional PASS and 6/13 FAIL. CQ-01's automatic-mode deviation from its historical manual protocol remains unresolved for formal qualification; later product governance does not retroactively waive it. CB-04 is not a positive G02 result.

See the [frozen gold](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-01-preparation/FROZEN-CANDIDATES-AND-GOLD.json), [Cookbook cases](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/CASE-RESULTS.json), [VAR cases](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/datasets/g02-var-01/phase-02-live/CASE-RESULTS.json) and [limitations](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/8f228185c4376a5141a81ff9c70c01ee5746915b61ae791a64499aabba7c6b0b/docs/relate-edition/agent-smith-cookbook/qualification/phase-02-live/LIMITATIONS-AND-DISPOSITION.md). These are selected original records, not the full historical evidence packages.

Recorded evidence does not establish execution, maliciousness or global absence. SMITH stays bounded to one hop and 32 facts. No arbitrary Cypher, write access or real-world transfer is demonstrated.
