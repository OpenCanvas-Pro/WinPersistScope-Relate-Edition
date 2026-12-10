<a name="readme-top"></a>

<div align="center">

<img src="assets/brand/winpersistscope-mark.svg" width="104" height="104" alt="WinPersistScope — shield, evidence and search" />

# WinPersistScope

**Read-only Windows persistence auditing and evidence-based threat hunting with PowerShell.**

[![License: MIT](https://img.shields.io/badge/License-MIT-028090?style=for-the-badge)](LICENSE)
[![PowerShell](https://img.shields.io/badge/PowerShell-5.1%20%7C%207-047E70?style=for-the-badge)](#requirements)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows-0078D6?style=for-the-badge)](#requirements)
[![Windows smoke tests](https://github.com/Lukskywalkerman/WinPersistScope/actions/workflows/windows-smoke.yml/badge.svg?branch=feature%2Finitial-readonly-scanner)](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/.github/workflows/windows-smoke.yml)
[![PRs by invitation](https://img.shields.io/badge/PRs-By%20Invitation-6b7280?style=for-the-badge)](CONTRIBUTING.md)

[![English](https://img.shields.io/badge/EN-English-0F766E?style=flat-square)](#readme-top) [![Português](https://img.shields.io/badge/PT--BR-Portugu%C3%AAs-0F766E?style=flat-square)](docs/language/README.pt-BR.md) [![Español](https://img.shields.io/badge/ES-Espa%C3%B1ol-0F766E?style=flat-square)](docs/language/README.es.md) [![Français](https://img.shields.io/badge/FR-Fran%C3%A7ais-0F766E?style=flat-square)](docs/language/README.fr.md) [![Deutsch](https://img.shields.io/badge/DE-Deutsch-0F766E?style=flat-square)](docs/language/README.de.md) [![Italiano](https://img.shields.io/badge/IT-Italiano-0F766E?style=flat-square)](docs/language/README.it.md)

[Quick Start](#quick-start) · [Coverage](#coverage-matrix) · [JSON Preview](#output-preview) · [Advanced Usage](#advanced-usage) · [Documentation](#deep-dive-documentation) · [Roadmap](#roadmap)

</div>

**Relate Edition (experimental WPF preview):** see the [preview README](relate-preview/README.md#graph-09-and-current-ui-validation--24-november-2026) for graph investigation guidance, progressive exploration and scoped local UI validation. Archived synthetic demonstrations and UI checks are separate from scanner detection claims and release qualification.


> [!IMPORTANT]
> **Development alpha — experimental report schema `0.1.2`. Not antivirus software.**
> This project collects limited evidence for defensive triage. `Review` is not a malware verdict, and **zero alerts does not mean the machine is malware-free**. The implementation is currently in the [draft development PR](https://github.com/Lukskywalkerman/WinPersistScope/pull/1), **not a stable release on `main`**.
>
> **Documentation-only `main`:** This README describes capabilities available exclusively in the development branch. The public `main` branch currently contains documentation and licensing, **not runnable scanner source or release binaries**. Links to code/tests below intentionally point to the development branch.
>
> **Want to contribute?** Start with a [public Issue](https://github.com/Lukskywalkerman/WinPersistScope/issues/new/choose). **Only collaborators explicitly invited after maintainer review may open official PRs.** See the [contribution policy](CONTRIBUTING.md); keep sensitive host information out of GitHub.

## <img src="assets/icons/mission.svg" width="25" height="25" alt="" /> Why this project exists

WinPersistScope began after a manual investigation of Windows startup mechanisms following an antivirus alert. The goal is to make a limited set of persistence checks **transparent, reproducible, approachable and privacy-conscious**.

The tool answers three questions:

1. **What did we collect?** Source, location and command or task definition.
2. **What could we inspect?** Local target existence, Authenticode result, optional SHA-256 and per-source errors.
3. **What remains unknown?** Unresolved targets, inaccessible files and sources that were not examined.

It inventories selected **configuration state**, not continuous endpoint activity. It is designed to complement, not replace, security products or professional incident response.

<a name="quick-start"></a>

## <img src="assets/icons/terminal.svg" width="25" height="25" alt="" /> Quick Start

**Requirements:** Windows; Windows PowerShell 5.1 or PowerShell 7. No third-party modules required. Standard-user permissions are adequate for much of the current scope; collection limitations are reported.

> [!NOTE]
> The commands below run from the root of the **development branch** (`feature/initial-readonly-scanner`). Review the source before running it on a device. `-NoProfile` avoids loading PowerShell profiles for this new process; it does not make a potentially compromised host trustworthy.

To obtain the code under development, check out that branch first:

~~~powershell
git clone https://github.com/Lukskywalkerman/WinPersistScope.git
cd WinPersistScope
git switch feature/initial-readonly-scanner
~~~

~~~powershell
# Windows PowerShell 5.1 — standard scan
powershell.exe -NoProfile -File .\src\WinPersistScope.ps1 -OutputPath .\scan-report.json
~~~

To collect hashes of accessible local targets, add `-IncludeHashes`:

~~~powershell
powershell.exe -NoProfile -File .\src\WinPersistScope.ps1 -OutputPath .\scan-report.json -IncludeHashes
~~~

For PowerShell 7, replace `powershell.exe` with `pwsh.exe`.

The tool does not remove autoruns, run discovered commands or upload your report. **It does write the report to the specified local path.** Keep that file private: paths and command arguments may contain sensitive data.

<a name="coverage-matrix"></a>

## <img src="assets/icons/layers.svg" width="25" height="25" alt="" /> Coverage Matrix

| Persistence mechanism / capability | State | What is actually implemented |
| :--- | :---: | :--- |
| **Startup folders** | ![Implemented](https://img.shields.io/badge/Implemented-2ea44f?style=flat-square) | Current-user and common Startup folders; `.lnk` target and arguments, `.url` metadata; `desktop.ini` separated as folder metadata. |
| **Run / RunOnce registry values** | ![Implemented](https://img.shields.io/badge/Implemented-2ea44f?style=flat-square) | Selected HKCU/HKLM keys, including WOW6432Node when accessible. |
| **Direct command target extraction** | ![Limited](https://img.shields.io/badge/Limited-d97706?style=flat-square) | Conservatively extracts direct absolute local paths; distinguishes indirect hosts and unresolved commands. Does **not** decode or run payloads. |
| **Authenticode / local SHA-256** | ![Implemented](https://img.shields.io/badge/Implemented-2ea44f?style=flat-square) | Signature metadata for eligible local files; optional hashing; unavailable checks remain explicit. |
| **Scheduled Tasks inventory** | ![Preview](https://img.shields.io/badge/Opt--in%20preview-d97706?style=flat-square) | Uses `Get-ScheduledTask` when `-IncludeScheduledTasks` is supplied; stores definitions, action text, task state and trigger **counts**. |
| **Compare two task inventories** | ![Preview](https://img.shields.io/badge/Local%20utility-d97706?style=flat-square) | Identity, recorded actions, states and trigger counts, with aggregate-only terminal output. |
| **Services, WMI, other user profiles** | ![Planned](https://img.shields.io/badge/Planned-64748b?style=flat-square) | Not currently collected. |
| **Historical baseline, threat scoring, remediation** | ![Not implemented](https://img.shields.io/badge/Not%20implemented-64748b?style=flat-square) | Under research or deliberately outside scope; no malware reputation lookups or cleanup. |

**Current ATT&CK scope:** Startup folders and Run/RunOnce entries both relate to [T1547.001](https://attack.mitre.org/techniques/T1547/001/); the task inventory relates to [T1053.005](https://attack.mitre.org/techniques/T1053/005/). These are **mechanism mappings, not detection coverage claims**. The high-level task API does not guarantee visibility of deliberately hidden tasks.

**Provisional review heuristics:** the two existing textual hints (writable/temporary directories and encoded PowerShell switches) now run through a deterministic, versioned internal rule catalog (`WPS-P001`/`WPS-P002`). **No new alert categories, scoring or detection claims** were introduced, and rule IDs are **not yet included in JSON reports**. See [heuristic design and synthetic tests](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/docs/engineering/heuristics-prototype-v0.md) and [Issue #11](https://github.com/Lukskywalkerman/WinPersistScope/issues/11).

<a name="output-preview"></a>

## <img src="assets/icons/json.svg" width="25" height="25" alt="" /> Output Preview

The scanner writes local, structured JSON. This **abbreviated, fully synthetic** example uses actual field names and value types from report schema `0.1.2`; omitted fields are present in complete reports.

~~~json
{
  "SchemaVersion": "0.1.2",
  "Summary": {
    "Findings": 1,
    "NeedsReview": 1,
    "CollectionErrors": 0,
    "Inspection": {
      "ArtifactsCollected": 1,
      "LaunchCandidates": 1,
      "FolderMetadata": 0,
      "SignatureInspectionCompleted": 0,
      "HashingRequested": false
    },
    "ScheduledTaskCollection": {
      "Requested": false,
      "Status": "NotRequested",
      "Collected": 0
    }
  },
  "Findings": [
    {
      "SourceType": "UserStartup",
      "Name": "ExampleShortcut.lnk",
      "TargetExists": false,
      "SignatureStatus": "NotChecked",
      "HashStatus": "NotRequested",
      "ReviewLevel": "Review"
    }
  ],
  "ScheduledTasks": [],
  "CollectionErrors": []
}
~~~

See the [complete synthetic report](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/examples/synthetic-report.json). Real reports can include usernames, paths, task commands and other private information; do not post them publicly.

<a name="requirements"></a>

## <img src="assets/icons/cpu.svg" width="25" height="25" alt="" /> Requirements

| Component | Requirement |
| :--- | :--- |
| Operating system | Windows |
| PowerShell engines | Windows PowerShell `5.1` or PowerShell `7` (`pwsh.exe`) |
| Dependencies | Built-in Windows / PowerShell capabilities; no third-party PowerShell modules |
| Privileges | Standard user for much of the initial scope; inaccessible sources are recorded as errors or limitations |
| Network / telemetry | No intentional remote reputation checks, uploads or telemetry in the scanner |

<a name="advanced-usage"></a>

## <img src="assets/icons/settings.svg" width="25" height="25" alt="" /> Advanced Usage

### 1. Experimental Scheduled Tasks inventory (off by default)

~~~powershell
# PowerShell 5.1
powershell.exe -NoProfile -File .\src\WinPersistScope.ps1 -IncludeScheduledTasks -OutputPath .\scan-tasks-ps51.json

# PowerShell 7
pwsh.exe -NoProfile -File .\src\WinPersistScope.ps1 -IncludeScheduledTasks -OutputPath .\scan-tasks-ps7.json
~~~

Task definitions appear in a separate top-level `ScheduledTasks` array, not within the Startup/Run `Findings` count. `Summary.ScheduledTaskCollection` records `Requested`, `Status`, `SourceItemsSeen`, `Collected`, `ErrorCount` and known limitations. **`Completed` only means the high-level provider finished.** It does not prove that hidden tasks or every possible task source were examined.

Task actions and arguments are stored as **data only**; no task is started, registered, stopped or changed.

### 2. Compare local Scheduled Tasks reports

~~~powershell
.\tools\Compare-TaskReports.ps1 -ReportA .\scan-tasks-ps51.json -ReportB .\scan-tasks-ps7.json
~~~

The tool prints only aggregate counts for shared and unique task identities, state differences, recorded actions, trigger **count** differences, duplicate identities and collection errors. It compares existing JSON; no Registry or Task Scheduler changes occur.

**Important:** trigger **definitions** are not collected yet. A matching count does not prove matching trigger configurations. A task's `State` can also change naturally between scans. The comparison does not establish an absence of malware.

### 3. Run tests

~~~powershell
# Minimal host smoke test
.\tests\Smoke.Tests.ps1

# Synthetic parser, task and report-comparison tests
.\tests\RegistryCommand.Tests.ps1
.\tests\InspectionSummary.Tests.ps1
.\tests\ScheduledTasks.Tests.ps1
.\tests\TaskReportComparison.Tests.ps1

# Optional live Windows Scheduled Tasks smoke test
.\tests\ScheduledTasks.Smoke.Tests.ps1
~~~

The [Windows CI workflow](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/.github/workflows/windows-smoke.yml) runs the tests on both PowerShell engines. CI success confirms tests executed successfully on the runner, not general threat-detection efficacy.

<a name="deep-dive-documentation"></a>

## <img src="assets/icons/book.svg" width="25" height="25" alt="" /> Deep-Dive Documentation

<details>
<summary><strong><img src="assets/icons/troubleshoot.svg" width="17" height="17" alt="" /> Troubleshooting: PowerShell execution policy</strong></summary>

If PowerShell reports that the downloaded script is not digitally signed, **do not disable antivirus or blindly bypass execution policy**. Check the effective policies and Mark-of-the-Web:

~~~powershell
Get-ExecutionPolicy -List
Get-Item .\src\WinPersistScope.ps1 -Stream Zone.Identifier -ErrorAction SilentlyContinue
~~~

For `RemoteSigned` only, once you have inspected and verified this specific repository copy, the file's Internet-origin marker can be removed selectively:

~~~powershell
Get-Content .\src\WinPersistScope.ps1
Unblock-File -LiteralPath .\src\WinPersistScope.ps1
~~~

`Unblock-File` does **not** verify or digitally sign code. Other downloaded `.ps1` files may still have their own marks. Do not recursively unblock a folder or override organizational policies. If `AllSigned`, `Restricted`, `MachinePolicy` or `UserPolicy` applies, follow the device's security requirements.

Microsoft: [Unblock-File](https://learn.microsoft.com/powershell/module/microsoft.powershell.utility/unblock-file) · [Execution Policies](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_execution_policies).

</details>

<details>
<summary><strong><img src="assets/icons/evidence.svg" width="17" height="17" alt="" /> Evidence and inspection coverage (schema 0.1.2)</strong></summary>

`Summary.Inspection` distinguishes `ArtifactsCollected`, `LaunchCandidates`, `FolderMetadata`, `TargetFilesFound`, `SignatureStatusCounts`, `SignatureInspectionCompleted`, `HashingRequested` and `HashesComputed`.

- `desktop.ini` in a Startup folder is recorded as `ArtifactKind = FolderMetadata`, not as a launch candidate.
- `SignatureStatus = Unavailable` means the signature inspection could not be completed; it is not an Authenticode verdict of `Valid` or `NotSigned`.
- `SignatureInspectionHint = PossiblePackagedAppExecutionAlias` is a diagnostic **hypothesis** for paths resembling Windows packaged-app aliases, not a confirmed cause or publisher verification.
- `HashStatus = NotRequested` means the hashing switch was not supplied. `HashStatus = Unavailable` means hashing was requested but could not be completed.
- `CollectionErrors` records inspection failures, including a `Category` where available.

Never change WindowsApps permissions just to silence a signature-read error.

</details>

<details>
<summary><strong><img src="assets/icons/findings.svg" width="17" height="17" alt="" /> Findings, resolution states and uncertainty</strong></summary>

- `ReviewLevel = Review`: a simple heuristic asks for manual review; **not** a malware diagnosis.
- `ReviewLevel = Informational`: no implemented heuristic fired; **not** a safety verdict.
- `CommandResolution = DirectLocalCandidate`: an absolute local path was syntactically extracted; its file may still be absent or inaccessible.
- `CommandResolution = IndirectHost`: a known launcher was identified, but its payload was **not** assessed.
- `CommandResolution = Unresolved / UnresolvedEnvironment / NonLocalOrUnresolved`: no eligible direct local path could be extracted safely.
- `Summary.RegistryDirectCandidates` counts syntactically extracted targets; it is **not** a detection or security-coverage percentage.

An unsigned binary can be legitimate. A signed binary can still be malicious. A `Get-AuthenticodeSignature` `Valid` result must not be described as a clean-host or clean-payload verdict.

</details>

## <img src="assets/icons/safety.svg" width="25" height="25" alt="" /> Safety & Privacy

- **Read-only persistence inspection:** no deletion, quarantine, automatic autorun repair, Registry modifications or execution of collected commands/tasks.
- **Local output:** the tool **writes a JSON report** in the location you choose; comparison tools read locally stored reports.
- **Privacy-first:** no built-in telemetry, cloud upload or intentional remote reputation lookup.
- **Evidence boundaries:** errors, skipped targets and unexamined sources are recorded rather than silently treated as safe.
- **Protect reports:** JSON may contain usernames, paths, command-line secrets and task arguments. Keep it private; use only synthetic data in public GitHub issues and PRs.
- **Privacy transparency:** read the [Privacy Notice](PRIVACY.md) and [field inventory / threat model](docs/privacy/data-inventory.md) before using or sharing outputs. The project has **not** certified LGPD/GDPR compliance, and any future hosted/graph processing remains blocked pending separate legal/security review ([Issue #19](https://github.com/Lukskywalkerman/WinPersistScope/issues/19)).

<a name="roadmap"></a>

## <img src="assets/icons/map.svg" width="25" height="25" alt="" /> Roadmap

- [x] **Foundation:** initial read-only Startup / Run collectors, conservative parser, signature inspection and Windows PowerShell 5.1/7 CI smoke tests.
- [x] **Experimental preview:** opt-in Scheduled Tasks inventory and aggregate-only task-report comparator; paired local 5.1/7 tests performed on one workstation.
- [ ] **Coverage validation:** additional hosts and privilege conditions; evaluate second-source task corroboration and Windows Service collectors ([Issue #4](https://github.com/Lukskywalkerman/WinPersistScope/issues/4)).
- [ ] **Evidence evolution:** versioned comparison of persistence snapshots, explicit uncertainty and explainable changes ([Issue #5](https://github.com/Lukskywalkerman/WinPersistScope/issues/5)).
- [ ] **Distribution & UX:** safe one-click launcher, approachable visual report and code signing ([Issue #2](https://github.com/Lukskywalkerman/WinPersistScope/issues/2)).
- [ ] **Research-driven expansion:** additional collectors, synthetic fixtures, independent testing and defensive documentation.
- [ ] **Benchmark readiness:** validate dataset licensing and source-level comparability without treating event logs as static snapshots or claiming detection efficacy ([design notes](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/docs/testing/benchmark-readiness-v0.md), [Issue #14](https://github.com/Lukskywalkerman/WinPersistScope/issues/14)).

Roadmap items are plans, not existing capabilities.

## <img src="assets/icons/contribute.svg" width="25" height="25" alt="" /> Contributing & License

**The community is welcome to propose ideas and report problems. Pull Requests to the official repository are invitation-only.** The contribution path is:

1. **Open a public [Issue](https://github.com/Lukskywalkerman/WinPersistScope/issues/new/choose).** Choose the Bug, Feature, or Research/Evidence form (or Blank issue for other topics). Describe the goal, affected behavior and safe, reproducible evidence. **Never publish live scan reports, personal paths, commands, credentials, malware samples or private host details.** For vulnerabilities use the [private security reporting route](SECURITY.md), not an Issue.
2. **Maintainer triage and proposal review.** The maintainer may ask for clarification, check duplicates, assess defensive value, scope, feasibility and privacy/security implications, and decide whether to accept, defer or decline the proposal. **An Issue being opened, discussed or accepted is not permission to submit a PR.**
3. **Candidate evaluation, when code collaboration is useful.** Anyone interested in implementing an accepted change can express that interest in the Issue. The maintainer may assess relevant technical work, PowerShell/Windows compatibility, synthetic testing and responsible evidence handling. This is a technical, case-by-case evaluation, **not automatic admission**.
4. **Explicit collaborator invitation.** Only after approval does the maintainer invite the candidate as a GitHub collaborator with official-repository access for a defined contribution scope. **Do not assume access or create an official PR before an invitation.** The maintainer controls invitation and revocation.
5. **PR, validation and integration decision.** An invited collaborator submits a focused PR, links the Issue, completes the [PR review template](.github/pull_request_template.md) and provides reproducible synthetic tests. The required `smoke` check must pass, and the maintainer assesses safety, compatibility and scope before deciding whether to merge. **A green CI result or collaborator status is not a promise of integration.** The existing branch rules require PR + `smoke`; mandatory code-owner approval is a **separate rule that must be activated and verified in GitHub Settings**. Until then, maintainer sign-off is a project policy, not an enforced check. See the [maintainer review gate](docs/community/maintainer-review-policy.md).
6. **Resolution and attribution.** We document the outcome in the Issue, link an approved PR/commit when applicable, and recognize contributions appropriately.

**What remains private:** the proposed Collective Evidence Graph / Neo4j backend, its curated evidence, credentials and research infrastructure are managed exclusively by project administration. Approval to work on the open-source scanner **never** grants access to the internal graph or authority to admit evidence. Publicly released MIT-licensed code can still be used and forked under its license; invitation controls apply to PR submission **to this official repository**, not to those license rights.

Project governance: [Intellectual property](INTELLECTUAL_PROPERTY.md) · [Name and logo](TRADEMARK_POLICY.md) · [Voluntary funding](FUNDING.md). Approved by the maintainer on 2026-11-08, effective upon integration into `main`; existing MIT rights are preserved and financial channels remain unactivated.

For the complete contributor policy, see [CONTRIBUTING.md](CONTRIBUTING.md). Public documentation is in the [Wiki](https://github.com/Lukskywalkerman/WinPersistScope/wiki/Home).

Public documentation: [Wiki Home](https://github.com/Lukskywalkerman/WinPersistScope/wiki/Home) and [Wiki FAQ](https://github.com/Lukskywalkerman/WinPersistScope/wiki/FAQ), with a custom sidebar and footer. The versioned Wiki source mirrors are in [docs/wiki/](https://github.com/Lukskywalkerman/WinPersistScope/tree/feature/initial-readonly-scanner/docs/wiki/). Maintainer planning remains in [repository administration](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/docs/community/repository-administration.md) and the [Discussions launch kit](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/docs/community/discussions-launch-kit.md); Discussions is **not enabled**.

CI quality controls include [experimental PSScriptAnalyzer static analysis and a staged weekly Dependabot configuration](https://github.com/Lukskywalkerman/WinPersistScope/blob/feature/initial-readonly-scanner/docs/testing/static-analysis-and-dependencies.md). The lint job is separate from the required `smoke` check; Dependabot version updates require the configuration to reach the default branch.

Licensed under the [MIT License](LICENSE). Development code is in [PR #1](https://github.com/Lukskywalkerman/WinPersistScope/pull/1), currently a draft; no validated security release has been tagged.
