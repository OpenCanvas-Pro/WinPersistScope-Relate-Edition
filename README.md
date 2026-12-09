<a name="readme-top"></a>

<div align="center">

<img src="assets/brand/WinPersistScope-Relate-Hero.png" width="100%" alt="WinPersistScope Relate Edition — Research Preview. Interactive evidence graphs and governed local AI. An OpenCanvas Pro project." />

[![License: MIT](https://img.shields.io/badge/License-MIT-028090?style=for-the-badge)](LICENSE)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows-0078D6?style=for-the-badge)](#requirements)
[![Graph engine: Relate 1.2.0](https://img.shields.io/badge/Graph%20Engine-Relate%201.2.0-147D64?style=for-the-badge)](docs/architecture/HOW-WE-USE-RELATE.md)
[![Optional AI: Gemma 4](https://img.shields.io/badge/Optional%20AI-Gemma%204-6750A4?style=for-the-badge)](#agent-smith)
[![Local-first](https://img.shields.io/badge/Privacy-Local%20First-047E70?style=for-the-badge)](PRIVACY.md)
[![Research Preview](https://img.shields.io/badge/Status-Research%20Preview-64748B?style=for-the-badge)](#limitations)
[![English](https://img.shields.io/badge/EN-English-0F766E?style=for-the-badge)](#readme-top)

An open-source project by **OpenCanvas Pro™** · Created and maintained by Lucindo Tomiosso Jr.

[Judges' Guide](JUDGES-GUIDE.md) · [Quick Start](#quick-start) · [Research](docs/research/README.md) · [Architecture](docs/architecture/README.md) · [Documentation](docs/README.md) · [**Wiki**](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/wiki)

</div>

> [!IMPORTANT]
> **Research preview — admitted synthetic datasets only.** Private standard-user Core qualification has been reported for the frozen candidate and native launcher. The optional-AI successor, public package, privacy review, video and release remain pending. No production or malware-detection qualification is claimed.

<a name="overview"></a>

## <img src="assets/icons/mission.svg" width="25" height="25" alt="" /> Why WinPersistScope?
Explore recorded Windows persistence evidence as a local graph, inspect relationships and optionally ask bounded natural-language questions. This research preview uses admitted synthetic snapshots, not live endpoint telemetry or malware verdicts.

<a name="quick-start"></a>

## <img src="assets/icons/terminal.svg" width="25" height="25" alt="" /> Quick Start
A qualified public Windows x64 package, checksums, final requirements and video will be linked after distribution review. The private native launcher has been exercised under a standard-user Restricted-policy VM; this is not public release approval. Start with the [Judges' Guide](JUDGES-GUIDE.md).

<details>
<summary><b>Explore without AI</b></summary>

Activate G02, open Investigation Workspace and explore the graph or run Guided investigation. Ollama and Gemma are not required for this path; other runtime prerequisites apply.

</details>
<details>
<summary><b>Optional local AI setup</b></summary>

SMITH uses the approved Gemma 4 E4B profile through Ollama. Identity verification, preflight and preparation are distinct. Assisted installation is pending qualification.

</details>

<a name="problem"></a>

## <img src="assets/icons/findings.svg" width="25" height="25" alt="" /> The problem
Startup entries, registry values and scheduled tasks can be difficult to interpret in isolation. Graphs connect recorded observations without treating a recorded artifact as proof of execution or maliciousness.

<a name="relate"></a>

## <img src="assets/icons/contribute.svg" width="25" height="25" alt="" /> Powered by Relate
Relate provides the local graph engine for admitted snapshots and bounded retrieval. Integration uses a supervised CLI, not an in-process .NET binding.

**[How we use Relate — capabilities and application boundaries](docs/architecture/HOW-WE-USE-RELATE.md)**

The [Relate Capability Utilization Matrix](docs/architecture/RELATE-CAPABILITY-UTILIZATION-MATRIX.md) provides a detailed breakdown of native Relate capabilities, WinPersistScope contributions, experimental features and future research opportunities.

<details>
<summary><b>Integration and governance</b></summary>

The host binds a plan to admitted context, supervises read-only retrieval and validates returned facts. The model does not receive unrestricted Cypher or write authority. [Architecture](docs/architecture/README.md).

</details>

<a name="graph-exploration"></a>

## <img src="assets/icons/layers.svg" width="25" height="25" alt="" /> Interactive Graph Exploration
Organic, Hierarchical and Radial layouts; Progressive Exploration; Ghosted Frontier; Structural Groups; investigation priorities; properties and expanded workspace. Ghosted context is distinct from admitted answer evidence. Final screenshots pending.

<details>
<summary><b>Synthetic datasets</b></summary>

| Corpus | Nodes | Directed relationships | Guided |
|---|---:|---:|---|
| G02 | 51 | 47 | Supported |
| G02-VAR-01 | 62 | 59 | Unavailable |

Both support selected experimental SMITH operations subject to readiness and admission.

</details>

<a name="agent-smith"></a>

## <img src="assets/icons/smith-glasses-d2.svg" width="25" height="25" alt="" /> Agent SMITH
An experimental local investigation component combining bounded planning, governed retrieval and claim validation.

**[Investigation Cookbook — 13 selected formulations](docs/user-guide/SMITH-COOKBOOK.md)**

<details>
<summary><b>Same question, different admitted graph</b></summary>

`Describe the recorded attributes of TASK-0000.`

| Attribute | G02 | VAR |
|---|---|---|
| Task | SyntheticTask | VarTaskPrimary |
| State | Ready | Disabled |
| Trigger count | 1 | 3 |

D-002 maintainer observations displayed 9/9 claims validated, 9/9 answer coverage and 7/9 narrative coverage in both cases. Original receipt reconciliation is pending. Selected examples are not unbiased accuracy measurements.

</details>

<a name="research"></a>

## <img src="assets/icons/evidence.svg" width="25" height="25" alt="" /> Research & Scientific Evidence

[Foundational research report](docs/research/literature/RESEARCH-REPORT.md) · [BibTeX](docs/research/literature/references.bib) — historical research foundation: 24 selected works/documents and 60 technical references; non-systematic review.
Historical consolidation: **797 distinct textual questions**, **3,246 heterogeneous evaluation records**, **51 artifact/phase groups** and **622 consulted content sources**. The publication-designated subset contains 424 questions and 591 records.

<details>
<summary><b>Methodology, negative results and reproducibility</b></summary>

These counts are recovered coverage, not independent model calls or experiments. Historical NO_GO outcomes, missing telemetry and protected holdouts remain distinct. See [research overview](docs/research/README.md). The [Agent SMITH consolidated research report](docs/research/agent-smith/RESEARCH-REPORT.md) summarizes the methodology, milestones, quantitative results and limitations. Historical matrices and manifests remain preserved in repository history; publication and distribution review remain pending.

</details>

<a name="architecture"></a>

## <img src="assets/icons/cpu.svg" width="25" height="25" alt="" /> Architecture
```mermaid
flowchart LR
 UI[WPF workspace] --> G[Guided on G02]
 UI --> S[SMITH]
 S <-->|Local planning| O[Ollama / Gemma]
 G --> H[Host policy]
 S --> H
 H --> B[Supervised bridge]
 B --> R[Relate CLI]
 R --> D[(Admitted snapshot)]
 B --> V[Validated facts]
 V --> UI
```

Conceptual overview; not a new source audit. [Architecture details](docs/architecture/README.md).

<a name="requirements"></a>

## <img src="assets/icons/settings.svg" width="25" height="25" alt="" /> System Requirements

The research preview separates Core exploration from optional local AI.

| Component | Core | Optional AI |
|---|---|---|
| Windows x64 | Required | Required |
| .NET Desktop 10.0.15 | Required for qualified private baseline | Required |
| Python workspace 3.14.0 and SMITH 3.13.0 | Required | Required |
| Relate 1.2.0 | Required | Required |
| Ollama 0.40.2 | Not required | Required |
| Gemma 4 E4B Instruct Q4_K_M | Not required | Required |

Versions describe the private qualification baseline; final installation instructions and artifact identities remain pending. Acquisition-assistance UI is under development, not an available release feature.

<a name="documentation"></a>

## <img src="assets/icons/book.svg" width="25" height="25" alt="" /> Documentation

**[Official Documentation Wiki](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/wiki)** — A structured portal for getting started, interactive graph exploration, Agent SMITH, Relate integration, architecture, scientific research, safety and the roadmap.

[Judges' Guide](JUDGES-GUIDE.md) · [Documentation index](docs/README.md). See the consolidated [Relate capability matrix](docs/architecture/RELATE-CAPABILITY-UTILIZATION-MATRIX.md), [foundational research](docs/research/literature/RESEARCH-REPORT.md), [Agent SMITH research report](docs/research/agent-smith/RESEARCH-REPORT.md) and [full investigation cookbook](docs/user-guide/AGENT-SMITH-INVESTIGATION-COOKBOOK.md).

<a name="limitations"></a>

## <img src="assets/icons/safety.svg" width="25" height="25" alt="" /> Safety, Privacy & Limitations
Synthetic evidence only; experimental semantic coverage. SMITH is bounded to at most 32 facts and one hop; visual exploration has separate scope. Recorded data does not establish execution, maliciousness or global absence. No production qualification, arbitrary dataset transfer or clean-VM distribution is claimed.

<a name="contributing"></a>

## <img src="assets/icons/evidence.svg" width="25" height="25" alt="" /> License & Acknowledgments
[MIT License](LICENSE) · [Security](SECURITY.md) · [Privacy Notice](PRIVACY.md) · [Contribution policy](CONTRIBUTING.md) · [Third-party notices](THIRD-PARTY-NOTICES.md).

This repository is dedicated to the Neo4j Relate hackathon submission and is maintained exclusively by the project maintainer. External contributions, Issues and Pull Requests are not accepted for this edition. Community collaboration is reserved for the WinPersistScope Desktop project. This policy does not restrict the rights granted by the MIT License.

### Development & Research Credits

WinPersistScope Relate Edition was developed through a human-led, AI-assisted research and software engineering workflow.

| Credit | Role and contribution |
|---|---|
| **Lucindo Tomiosso Jr.** | Project Creator, Lead Developer & Maintainer — research direction, architecture, engineering, validation and governance. |
| **[ChatGPT — OpenAI](https://chatgpt.com/)** | AI Research & Architecture Assistant — research synthesis, architectural analysis, documentation and qualification review. |
| **[Codex — OpenAI](https://openai.com/codex/)** | AI Software Engineering Assistant — implementation, testing, debugging and technical qualification support. |

AI assistance is acknowledged for transparency. All architectural decisions, research classifications, acceptance criteria and publication approvals remain under human maintainer responsibility. These credits do not confer repository permissions, maintainer status or copyright ownership, and do not imply sponsorship or endorsement by OpenAI.

Relate, .NET/WPF, Python, MSAGL, Ollama and Gemma are integrated technologies, not endorsements. [OpenCanvas Pro](https://www.opencanvaspro.com). WinPersistScope website publication pending.
