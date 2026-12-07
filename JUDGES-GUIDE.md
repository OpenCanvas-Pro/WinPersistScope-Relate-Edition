# Judges' Guide — WinPersistScope Relate Edition

**Draft · 7 December 2026** · [Project overview](README.md)

Choose an evaluation path. Distribution and video are pending; time targets are editorial, not measured installation times.

## A — Watch (target: under 3 minutes)
The forthcoming video introduces the problem, Relate, graph exploration and evidence-grounded SMITH investigation. Link pending.

## B — Explore without AI (target: 5 minutes after setup)
1. Open the qualified Windows package when available.
2. Activate G02 in Datasets and open Investigation Workspace.
3. Inspect 51 nodes and 47 directed relationships; compare the three layouts.
4. Select an eligible root and reveal successive hops. Dashed elements are unrevealed context.
5. Run an available Guided investigation and inspect its receipt in Evidence Explorer.

Guided is G02-only and requires no Ollama or Gemma. Other runtime prerequisites apply.

## C — Investigate with local AI
Verify and prepare the approved local model. Ask SMITH:

`Describe the recorded attributes of TASK-0000.`

G02 expected recorded task: SyntheticTask, Ready, one trigger. Inspect Supporting evidence and Execution details. Switch to G02-VAR-01 and repeat: VarTaskPrimary, Disabled, three triggers. These selected cases previously displayed 9/9 claims and answer coverage, 7/9 narrative coverage. Live outcomes depend on admission and runtime state.

Neither task is a malware verdict.

[More investigation recipes](docs/user-guide/SMITH-COOKBOOK.md) · [How we use Relate](docs/architecture/HOW-WE-USE-RELATE.md).

## D — Verify
Read the [research overview](docs/research/README.md) and [architecture](docs/architecture/README.md). The [Master Evaluation review copy](docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/README.md), including its [workbook](docs/relate-edition/research/agent-smith/SMITH-MASTER-EVALUATION/MASTER-EVALUATION-WORKBOOK.xlsx), is available in this private repository. Reproduction instructions and public release remain pending. Negative results and limitations accompany successes.

No real endpoint report or cloud AI key is required for these intended synthetic scenarios. Do not bypass Windows security controls to run an unqualified package.

Installer, ZIP, checksums, video and final requirements: pending.
