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

[Official Demo](https://www.youtube.com/watch?v=PIcwgZKBZEg) · [Devpost](https://devpost.com/software/winpersistscope-relate-edition) · [Judges' Guide](JUDGES-GUIDE.md) · [Quick Start](#quick-start) · [Research](docs/research/README.md) · [Architecture](docs/architecture/README.md) · [Documentation](docs/README.md) · [Screenshots](docs/SCREENSHOT-GALLERY.md) · [**Wiki**](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/wiki)

</div>

> [!IMPORTANT]
> **Research Preview · Synthetic data only.** Explore recorded evidence, not live endpoints. No malware verdicts or production qualification.

<a name="overview"></a>

## <img src="assets/icons/mission.svg" width="25" height="25" alt="" /> What is WinPersistScope?
Windows programs can be configured to start automatically through startup entries, registry values or scheduled tasks. These mechanisms can support legitimate software or unwanted persistence. A recorded task may reference a command and a file path; understanding the connections matters as much as reading individual entries.

WinPersistScope is a Windows research application for security researchers, analysts and learners exploring this kind of recorded evidence. It uses **Neo4j Relate** to make relationships visible in an interactive local graph, with optional evidence-grounded assistance from Agent SMITH.

### Choose your experience

| Path | What to do | What to look for |
|---|---|---|
| Watch | Watch the [official 1:55 demonstration](https://www.youtube.com/watch?v=PIcwgZKBZEg). | The problem, graph exploration and a bounded investigation. |
| Explore without AI | After setup, open the demo dataset and Investigation Workspace. | Expand connections, compare layouts and inspect a Guided investigation receipt. |
| Investigate with local AI | Verify and prepare the approved local model, then ask SMITH a supported question. | A response with supporting evidence and execution details. |

Start with the [Judges' Guide](JUDGES-GUIDE.md). The [portable Research Preview](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/releases/tag/v0.1.0-relate) is available. The [official demonstration](https://www.youtube.com/watch?v=PIcwgZKBZEg) and [hackathon submission](https://devpost.com/software/winpersistscope-relate-edition) are available. No installation time is claimed.

### Official demonstration

[![Watch the official WinPersistScope Relate Edition demonstration (1:55)](https://img.youtube.com/vi/PIcwgZKBZEg/hqdefault.jpg)](https://www.youtube.com/watch?v=PIcwgZKBZEg)

[Watch on YouTube](https://www.youtube.com/watch?v=PIcwgZKBZEg) · [View the project on Devpost](https://devpost.com/software/winpersistscope-relate-edition)

<a name="quick-start"></a>

## <img src="assets/icons/terminal.svg" width="25" height="25" alt="" /> Quick Start
Download the [Windows x64 portable package and SHA256SUMS](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/releases/tag/v0.1.0-relate), verify the checksum, extract the archive and follow the [Quick Start](QUICK-START.md) and [Setup](docs/SETUP.md) instructions to use the governed native launcher. The application package requires external Core runtimes: .NET Desktop, two Python versions and Relate. Ollama and Gemma are optional for local AI. See [System Requirements](#requirements). Do not disable Windows security controls to run the preview.

> [!NOTE]
> Windows SmartScreen may display an unrecognized application warning on first launch. Verify the downloaded ZIP before execution and follow the [first-launch guidance](docs/SETUP.md#windows-smartscreen--first-launch). A matching checksum verifies package integrity, not software safety or publisher identity.

<details>
<summary><b>Explore without AI</b></summary>

Activate the demo dataset (G02), open Investigation Workspace and explore the graph or run Guided investigation. Ollama and Gemma are not required for this path; other runtime prerequisites apply.

</details>
<details>
<summary><b>Optional local AI setup</b></summary>

SMITH uses the approved Gemma 4 E4B profile through Ollama. Identity verification, preflight and preparation are distinct. Follow the documented manual provisioning steps in [Setup](docs/SETUP.md).

</details>

<a name="problem"></a>

## <img src="assets/icons/findings.svg" width="25" height="25" alt="" /> The problem
A table can represent the same relationships using joins; a graph makes the relationships and traversal paths directly explorable. The following conceptual example illustrates why connected context matters. It is not a claim about a specific dataset or an observed execution.

![Conceptual graph: a recorded scheduled task references a recorded command, which references a recorded file path.](assets/brand/recorded-context-graph.svg)

A connection in the graph is a recorded observation, not proof that a command ran or that a file is malicious.

<a name="relate"></a>

## <img src="assets/icons/contribute.svg" width="25" height="25" alt="" /> Powered by Relate
Relate provides persistent local graph storage and Cypher retrieval, so the application can inspect connected evidence without relying on a model to invent relationships. Integration uses a supervised CLI, not an in-process .NET binding. WinPersistScope supplies the investigation workspace, admission policy and evidence validation.

**[How we use Relate — capabilities and application boundaries](docs/architecture/HOW-WE-USE-RELATE.md)**

The [Relate Capability Utilization Matrix](docs/architecture/RELATE-CAPABILITY-UTILIZATION-MATRIX.md) provides a detailed breakdown of native Relate capabilities, WinPersistScope contributions, experimental features and future research opportunities.

<details>
<summary><b>Integration and governance</b></summary>

The host binds a plan to admitted context, supervises read-only retrieval and validates returned facts. The model does not receive unrestricted Cypher or write authority. [Architecture](docs/architecture/README.md).

</details>

<details>
<summary><b>Download persistent Relate databases (.rl)</b></summary>

Both synthetic graph snapshots are available for independent inspection with Relate 1.2.0, without installing WinPersistScope or enabling Agent SMITH.

| Dataset | Nodes | Directed relationships | Database file |
|---|---:|---:|---|
| G02 — Reference Synthetic Corpus | 51 | 47 | [Download .rl](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/raw/refs/heads/main/resources/datasets/g02-rev55/database.rl) · [Dataset files](resources/datasets/g02-rev55/) |
| G02-VAR-01 — Controlled Structural Variation | 62 | 59 | [Download .rl](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/raw/refs/heads/main/resources/datasets/g02-var-01-rev1/database.rl) · [Dataset files](resources/datasets/g02-var-01-rev1/) |

Save each database in a separate directory, since both files are named database.rl. Inspect local copies and preserve the original snapshots. The dataset directories contain the accompanying resources for provenance and integrity review. Standalone database inspection is separate from WinPersistScope's governed dataset admission and investigation workflow.

</details>

<a name="graph-exploration"></a>

## <img src="assets/icons/layers.svg" width="25" height="25" alt="" /> Interactive Graph Exploration
Organic, Hierarchical and Radial layouts; Progressive Exploration; Ghosted Frontier (known eligible neighbors not yet revealed); Structural Groups (visual grouping of connected context); investigation priorities; properties and expanded workspace. Ghosted context is distinct from admitted answer evidence. [Explore the full screenshot gallery](docs/SCREENSHOT-GALLERY.md).

[![Interactive graph exploration](assets/screenshots/03-organic-layout.png)](docs/SCREENSHOT-GALLERY.md#organic-layout)

[![Progressive exploration](assets/screenshots/06-b-progressive-root.png)](docs/SCREENSHOT-GALLERY.md#progressive-exploration-b)

<details>
<summary><b>Synthetic datasets</b></summary>

| Corpus | Nodes | Directed relationships | Guided |
|---|---:|---:|---|
| Demo dataset (G02) | 51 | 47 | Supported |
| Variant dataset (G02-VAR-01) | 62 | 59 | Unavailable |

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

| G02 | G02-VAR-01 |
|---|---|
| [![G02 response](assets/screenshots/12-smith-G02.png)](assets/screenshots/12-smith-G02.png) | [![VAR response](assets/screenshots/13-smith-G02-VAR-01.png)](assets/screenshots/13-smith-G02-VAR-01.png) |

These are recorded attributes, not malware verdicts. See the evaluation table below for the observed results and limitations.

</details>

[![Directed relationship investigation](assets/screenshots/14-smith-VAR-directed-relationships.png)](docs/SCREENSHOT-GALLERY.md#directed-relationships)

[Supporting evidence and execution details](docs/SCREENSHOT-GALLERY.md#supporting-evidence-and-execution-details) · [Guided investigation](docs/SCREENSHOT-GALLERY.md#guided-investigation)

<a name="research"></a>

## <img src="assets/icons/evidence.svg" width="25" height="25" alt="" /> Research & Scientific Evidence

[Foundational research report](docs/research/literature/RESEARCH-REPORT.md) · [BibTeX](docs/research/literature/references.bib) — historical research foundation: 24 selected works/documents and 60 technical references; non-systematic review.

| Evaluation | Recorded result | What it does not establish |
|---|---|---|
| Same question across two datasets | 9/9 claims validated, 9/9 answer coverage and 7/9 narrative coverage per dataset | Selected maintainer executions on the released package, reconciled with original VM receipts; not an accuracy benchmark. Narrative coverage is a UI observation. |
| Original variant evaluation | 7/13 functional successes; 6/13 functional failures | Limited historical population, not general accuracy. |
| Complementary Cookbook evaluation | 6/6 functional successes | Selected cases; one historical authorization-protocol deviation. |
| Recovered research documentation | 797 distinct textual questions, 3,246 heterogeneous records, 51 groups and 622 sources | Historical coverage, not independent experiments or inference calls. |

<details>
<summary><b>Methodology, negative results and reproducibility</b></summary>

The publication-designated subset contains 424 questions and 591 records. Negative results, missing telemetry and protected future tests remain distinct. The thirteen selected Cookbook formulations reuse seven successful variant cases and six complementary cases; they are not thirteen new trials. See [research overview](docs/research/README.md). The [Agent SMITH consolidated research report](docs/research/agent-smith/RESEARCH-REPORT.md) summarizes the methodology, milestones, quantitative results and limitations. Historical matrices and manifests remain preserved. The released package was validated within its documented scope; detailed private evidence remains outside the release.

</details>

<a name="architecture"></a>

## <img src="assets/icons/cpu.svg" width="25" height="25" alt="" /> Architecture
```mermaid
flowchart LR
 UI("WPF workspace") --> G("Guided on G02")
 UI --> S("SMITH")
 S <-->|Local planning| O("Ollama / Gemma")
 G --> H{{Host policy}}
 S --> H
 H --> B("Supervised bridge")
 B --> R("Relate CLI")
 R --> D[(Admitted snapshot)]
 B --> V("Validated facts")
 V --> UI

 classDef workspace fill:#102D3D,stroke:#7DF8E1,color:#ECFFFC,stroke-width:2px
 classDef guided fill:#194550,stroke:#7DF8E1,color:#ECFFFC,stroke-width:2px
 classDef ai fill:#302744,stroke:#C4ABF0,color:#F5EFFF,stroke-width:2px
 classDef policy fill:#382F22,stroke:#FFCA66,color:#FFF3D6,stroke-width:2px
 classDef bridge fill:#102D3D,stroke:#ACC5CD,color:#ECFFFC,stroke-width:2px
 classDef storage fill:#194550,stroke:#69C9ED,color:#ECFFFC,stroke-width:2px
 classDef facts fill:#123C35,stroke:#7DF8E1,color:#ECFFFC,stroke-width:2px
 class UI workspace
 class G guided
 class S,O ai
 class H policy
 class B bridge
 class R,D storage
 class V facts
 linkStyle default stroke:#7397A3,stroke-width:2px
```

Conceptual overview; not a new source audit. [Architecture details](docs/architecture/README.md).

<a name="requirements"></a>

## <img src="assets/icons/settings.svg" width="25" height="25" alt="" /> System Requirements

The research preview separates Core exploration from optional local AI.

| Component | Core | Optional AI | Official download |
|---|---|---|---|
| Windows x64 | Required | Required | — |
| .NET Desktop Runtime 10.0.16 x64 | Required | Required | [Microsoft .NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) — select 10.0.16 Desktop Runtime x64 |
| Python Workspace 3.14.0 | Required | Required | [Python 3.14.0](https://www.python.org/downloads/release/python-3140/) |
| Python SMITH 3.13.0 | Required | Required | [Python 3.13.0](https://www.python.org/downloads/release/python-3130/) |
| Relate 1.2.0 | Required | Required | [Windows x64 executable](https://github.com/relatedb/relate/releases/download/v1.2.0/relate-windows-amd64.exe) · [Release v1.2.0](https://github.com/relatedb/relate/releases/tag/v1.2.0) |
| Ollama 0.40.2 | Not required | Required | [Official Ollama releases](https://github.com/ollama/ollama/releases) — select 0.40.2 |
| Gemma 4 E4B Instruct Q4_K_M | Not required | Required | [Exact model tag](https://ollama.com/library/gemma4:e4b-it-q4_K_M) (~6.6 GB) |

Install the exact required versions, not simply the latest available releases. Follow the [step-by-step Setup guide](docs/SETUP.md) for Python package versions, local runtime paths, package integrity verification and the optional AI loopback listener at `127.0.0.1:11434`. For Gemma 4, the model tag alone is not sufficient: the pinned digest and full preflight must match.

These are tested runtime versions for the portable Research Preview, not an installer. The launcher requires exact .NET Desktop 10.0.16 x64 with RollForward Disable. Core, Guided and the selected SMITH contrast were validated on a serviced Windows VM with four vCPUs and 16 GiB fixed RAM; this is not a minimum hardware specification. External runtimes and model weights are provisioned separately. Initial model loading and inference latency vary, and historical timeouts remain relevant. See [Setup](docs/SETUP.md), [Troubleshooting](docs/TROUBLESHOOTING.md) and [release status](docs/RELEASE-STATUS.md).

<a name="documentation"></a>

## <img src="assets/icons/book.svg" width="25" height="25" alt="" /> Documentation

**[Official Documentation Wiki](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/wiki)** — A structured portal for getting started, interactive graph exploration, Agent SMITH, Relate integration, architecture, scientific research, safety and the roadmap.

[Judges' Guide](JUDGES-GUIDE.md) · [Documentation index](docs/README.md). See the consolidated [Relate capability matrix](docs/architecture/RELATE-CAPABILITY-UTILIZATION-MATRIX.md), [foundational research](docs/research/literature/RESEARCH-REPORT.md), [Agent SMITH research report](docs/research/agent-smith/RESEARCH-REPORT.md) and [full technical investigation cookbook and evidence references](docs/user-guide/AGENT-SMITH-INVESTIGATION-COOKBOOK.md). For terminology, see the [glossary](docs/GLOSSARY.md).

<a name="limitations"></a>

## <img src="assets/icons/safety.svg" width="25" height="25" alt="" /> Safety, Privacy & Limitations
Synthetic evidence only; experimental semantic coverage. SMITH is bounded to at most 32 facts and one hop; visual exploration has separate scope. Recorded data does not establish execution, maliciousness or global absence. No production qualification, arbitrary dataset transfer or pristine-Windows qualification is claimed. In the selected release contrast, Gemma performed planning; the narrator call was withheld by the budget policy and final English responses were rendered deterministically from admitted claims.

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

Relate, .NET/WPF, Python, MSAGL, Ollama and Gemma are integrated technologies, not endorsements. [OpenCanvas Pro](https://www.opencanvaspro.com). [WinPersistScope](https://www.winpersistscope.com).
