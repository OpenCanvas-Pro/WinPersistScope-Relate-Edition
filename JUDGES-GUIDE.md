# Judges' Guide — WinPersistScope Relate Edition

**Evaluation guide · Updated 11 December 2026** · [Project overview](README.md) · [Wiki Home](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/wiki)

WinPersistScope explores recorded Windows persistence evidence as connected local graphs, with optional governed AI assistance. This is an independent hackathon research preview using synthetic data.

**Recommended path:** watch the demonstration, then explore the demo dataset without AI. The public package is available; the official video is available; installation and optional model acquisition times depend on the environment.

## A — Watch

The [official 1:55 demonstration](https://www.youtube.com/watch?v=PIcwgZKBZEg) introduces the problem, Relate, graph exploration and an evidence-grounded SMITH investigation. [Hackathon submission on Devpost](https://devpost.com/software/winpersistscope-relate-edition). The [official screenshot gallery](docs/SCREENSHOT-GALLERY.md) is available now.

## B — Explore without AI

1. Download the [portable Research Preview](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/releases/tag/v0.1.0-relate), verify the published checksum and follow [Setup](docs/SETUP.md) and [Quick Start](QUICK-START.md) using the native launcher. External Core runtimes are required; see [System Requirements](README.md#requirements).
   Windows SmartScreen may display a first-launch reputation warning. Follow [checksum verification and first-launch guidance](docs/SETUP.md#windows-smartscreen--first-launch); do not disable Windows security controls.
2. Activate the demo dataset (G02) in Datasets and open Investigation Workspace.
3. Inspect 51 nodes and 47 directed relationships; compare the three layouts.
4. Select an eligible root and reveal successive hops. Dashed elements are unrevealed context, not admitted answer evidence.
5. Run an available Guided investigation and inspect its receipt in Evidence Explorer.

[Graph exploration and Guided screenshots](docs/SCREENSHOT-GALLERY.md#organic-layout).

Guided investigation is deterministic and available on G02 only. Neither Ollama nor Gemma is required for this path.

## C — Investigate with local AI

After installing, verifying and preparing the approved local model, ask SMITH:

`Describe the recorded attributes of TASK-0000.`

| Recorded attribute | Demo dataset (G02) | Variant dataset (G02-VAR-01) |
|---|---|---|
| Task | SyntheticTask | VarTaskPrimary |
| State | Ready | Disabled |
| Trigger count | 1 | 3 |

Inspect Supporting evidence and Execution details, switch datasets and repeat the question. Selected maintainer executions on the released package returned 9/9 supported claims and 9/9 answer coverage per dataset, reconciled with original VM receipts; narrative coverage was 7/9 in the UI. Gemma performed planning; the narrator call was withheld by the budget policy and final rendering was deterministic. Live outcomes depend on admission and runtime readiness. Neither task is a malware verdict.

[G02 response](docs/SCREENSHOT-GALLERY.md#smith--g02) · [VAR response](docs/SCREENSHOT-GALLERY.md#smith--g02-var-01) · [Directed relationships](docs/SCREENSHOT-GALLERY.md#directed-relationships).

[Selected investigation recipes](docs/user-guide/SMITH-COOKBOOK.md) · [Full technical cookbook](docs/user-guide/AGENT-SMITH-INVESTIGATION-COOKBOOK.md).

## D — Verify

Read [How we use Relate](docs/architecture/HOW-WE-USE-RELATE.md) and [Architecture and governance](docs/architecture/README.md) to distinguish the graph engine from the application policy. The [Agent SMITH research report](docs/research/agent-smith/RESEARCH-REPORT.md) documents methodology, positive and negative results, and historical evidence references. The [research overview](docs/research/README.md) and [glossary](docs/GLOSSARY.md) provide further context.

## What to look for

- Connected evidence: relationships and paths can be explored directly in the graph.
- Local retrieval: Relate retrieves recorded facts; the host governs and validates the investigation.
- Dataset sensitivity: the same question can return different recorded attributes when the admitted dataset changes.
- Explicit limits: the original variant evaluation recorded 7/13 functional successes and 6/13 failures. Selected examples are not general accuracy measurements.

No real endpoint report or cloud AI key is required for the intended synthetic scenarios. Do not bypass Windows security controls.

The public package, checksums, source, both persistent datasets and installation instructions are available. The official demonstration is published. See [release status](docs/RELEASE-STATUS.md) for the bounded validation and limitations.
