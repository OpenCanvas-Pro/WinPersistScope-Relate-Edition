# Portable setup

## Verify the download

Download `WinPersistScope-Relate-Edition-v0.1.0.zip` and `SHA256SUMS` from the [official GitHub Release](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/releases/tag/v0.1.0-relate). In PowerShell, from the directory containing both files, run:

```powershell
Get-FileHash .\WinPersistScope-Relate-Edition-v0.1.0.zip -Algorithm SHA256
Get-Content .\SHA256SUMS
```

Compare the computed SHA-256 with the entry for the exact ZIP filename in SHA256SUMS. The qualified v0.1.0 ZIP SHA-256 is:

```text
b4d037d89aca29fa66f1d97ac0e10a0ff753870034c474ce0863c66e6a426107
```

If the hashes differ, do not extract or execute the package. Obtain a fresh copy from the official release. A matching checksum verifies package integrity against the published reference; it does not independently establish software safety or publisher identity.

## Windows SmartScreen — first launch

A first-launch Microsoft Defender SmartScreen warning was observed on the maintainer's Windows PC after downloading and extracting the published ZIP. The warning identified `Launch-WinPersistScope.exe` as an unrecognized application with an unknown publisher. This Research Preview does not have an established publisher reputation. Such a warning is not itself a specific malware detection or a guarantee of safety.

Proceed only if the package is verified, you trust the distribution source, and your security policy permits execution. If Windows or your organization blocks execution, stop and consult the appropriate administrator or security team. Do not disable SmartScreen, Microsoft Defender or other protections. See [Troubleshooting](TROUBLESHOOTING.md#windows-smartscreen-and-security-blocks).

## 1. Install the exact external prerequisites before launching

This is a portable Research Preview, not a self-contained installer. Complete the Core prerequisites even if you do not intend to use AI. The launcher does not download or install dependencies.

| Component | Required version | Where to obtain it |
|---|---|---|
| .NET Desktop Runtime x64 | 10.0.16 (includes .NET Core Runtime) | [Microsoft .NET 10 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) |
| Python for SMITH runtime | 3.13.0 | [Python 3.13.0](https://www.python.org/downloads/release/python-3130/) |
| Python for workspace | 3.14.0 | [Python 3.14.0](https://www.python.org/downloads/release/python-3140/) |
| Relate | 1.2.0 | [Windows x64 executable](https://github.com/relatedb/relate/releases/download/v1.2.0/relate-windows-amd64.exe) · [Release v1.2.0](https://github.com/relatedb/relate/releases/tag/v1.2.0) · [Source tag](https://github.com/relatedb/relate/tree/v1.2.0) |
| Ollama (optional AI only) | 0.40.2 | [Official Ollama releases](https://github.com/ollama/ollama/releases) |
| Gemma 4 (optional AI only) | gemma4:e4b-it-q4_K_M | [Exact Ollama model tag](https://ollama.com/library/gemma4:e4b-it-q4_K_M) (~6.6 GB); verify the pinned digest below |

Do not assume the latest release is compatible. Do not uninstall other versions needed by other projects. Install through trusted provider channels and follow local administrative policy. The .NET Desktop Runtime must be installed **before** running the launcher; otherwise its startup may fail before its own diagnostics appear.

For manual Relate provisioning, download the Windows x64 executable from the pinned release, verify it against the upstream [SHA256SUMS](https://github.com/relatedb/relate/releases/download/v1.2.0/SHA256SUMS), then place it in a trusted local directory outside the WPS payload as relate.exe. Use its actual absolute path in the configuration. If it is not on PATH, resolve that path manually in step 2.

Check the installed runtimes in PowerShell:

```powershell
& "$env:ProgramFiles\dotnet\dotnet.exe" --list-runtimes
py -0p
where.exe relate
```

The .NET list must include both Microsoft.NETCore.App 10.0.16 and Microsoft.WindowsDesktop.App 10.0.16. Other installed versions may coexist.

## 2. Locate the Python and Relate executables

Use the paths reported by py -0p and where.exe relate. The following block resolves the registered Python interpreters and Relate on PATH; if resolution fails, locate the approved executable manually and set its variable to the actual absolute path. Do not use placeholder paths.

```powershell
$smith = (& py -3.13 -c 'import sys; print(sys.executable)').Trim()
$workspace = (& py -3.14 -c 'import sys; print(sys.executable)').Trim()
$relate = (Get-Command relate.exe -CommandType Application -ErrorAction Stop).Source
$dotnet = "$env:ProgramFiles\dotnet"

& $smith --version
& $workspace --version
& $relate --version
```

Expected: Python 3.13.0, Python 3.14.0 and Relate v1.2.0. Stop if paths or exact versions do not match. If using a non-default x64 .NET installation, use its actual root and verify its runtimes.

## 3. Prepare the Python environment

The tested SMITH dependency set is jsonschema 4.25.1, attrs 25.4.0, referencing 0.37.0, rpds-py 0.30.0 and jsonschema-specifications 2025.9.1. Prefer a dedicated virtual environment to avoid changing shared Python installations. A Python 3.13 virtual environment with these versions was accepted by the public launcher and used in the maintainer's subsequent successful physical-PC SMITH checks. This does not establish that newer dependency versions are incompatible.

```powershell
$venv = "$env:LOCALAPPDATA\WinPersistScope-Relate\python313"
# Use a new dedicated directory; do not reuse an unrelated environment.
& $smith -m venv $venv
$smith = "$venv\Scripts\python.exe"
& $smith -m pip install "jsonschema==4.25.1" "attrs==25.4.0" "referencing==0.37.0" "rpds-py==0.30.0" "jsonschema-specifications==2025.9.1"
& $smith -m pip check
& $smith --version
```

Package installation requires access to a trusted package index. Stop on installation or dependency-check failure. No activation script or execution-policy change is required. Core exploration does not require Ollama or Gemma.

## 4. Extract and create the local configuration

Extract the complete verified ZIP to a short local folder. Keep the launcher files and candidate/ together. Open PowerShell in the extracted folder (the one containing Launch-WinPersistScope.exe), retaining the variables from the preceding steps.

```powershell
$config = [ordered]@{
    smithPython = $smith
    workspacePython = $workspace
    relate = $relate
    dotnetRoot = $dotnet
    stateRoot = "$env:LOCALAPPDATA\WinPersistScope-Relate\state"
}
New-Item -ItemType Directory -Path $config.stateRoot -Force | Out-Null
$config | ConvertTo-Json | Set-Content -LiteralPath ".\runtime-paths.local.json" -Encoding ASCII
Get-Content -LiteralPath ".\runtime-paths.local.json"
```

The script above assumes ASCII-only paths; for non-ASCII paths use UTF-8 without BOM instead (for example, [System.IO.File]::WriteAllText with a UTF8Encoding(false) instance). Review every path. The configuration is local, outside candidate/, and writable state must remain outside the entire extracted package. Do not modify manifests or payload files. If a configuration already exists, preserve it before replacing it.

## 5. Validate and launch

```powershell
.\Launch-WinPersistScope.exe --verify-envelope-only
.\Launch-WinPersistScope.exe --validate-only --runtime-config "$PWD\runtime-paths.local.json"
```

The first command verifies package membership and bytes. The second also validates prerequisite files and versions without starting the application. Expect PASS and Prerequisite file/version validation passed. Neither check establishes import readiness, model readiness or successful application startup.

If both succeed:

```powershell
.\Launch-WinPersistScope.exe --runtime-config "$PWD\runtime-paths.local.json"
```

Use a standard Windows account. If the launcher reports a process ID, confirm that the UI actually opens. Activate G02 in Datasets, open Investigation Workspace and confirm 51 nodes / 47 directed relationships. Run a Guided investigation and inspect its receipt. This is the Core path, with no LLM required.

## 6. Optional AI: Ollama and Gemma 4

Use the exact approved Ollama 0.40.2 executable and the installed gemma4:e4b-it-q4_K_M model. Model weights and external runtimes are not bundled. If the model is absent, acquire it separately using the official Ollama tooling and verify its identity; do not replace a shared model or substitute another version to pass a check.

```powershell
ollama --version
ollama list
ollama show gemma4:e4b-it-q4_K_M --modelfile
Get-NetTCPConnection -LocalPort 11434 -State Listen |
    Format-Table LocalAddress, LocalPort, State, OwningProcess
```

If the exact model tag is absent, and only after reviewing the download source and available disk space, use the approved Ollama CLI:

```powershell
ollama pull gemma4:e4b-it-q4_K_M
ollama list
```

Do not pull over an existing shared model automatically. A registry tag can change over time; if the downloaded identity differs from the pinned digest, stop optional AI setup rather than substituting or re-tagging a model. Core remains available without AI.

The approved model digest is dc35e8d9c6061baa6f0fa870975ab6932e2542b579b13ea0f199fa4bb7300c9c. Metadata is necessary but not sufficient: the full preflight also verifies executable bytes, listener identity, model files and frozen profile.

**Required local listener:** one attributable IPv4 listener at 127.0.0.1:11434, owned by the approved Ollama executable under the same Windows account. A wildcard listener such as 0.0.0.0 or :: is not accepted by the full preflight.

If the existing listener does not match, close WinPersistScope normally and ensure no other application is using Ollama. Exit Ollama through its tray menu, or stop your own foreground server normally. Do not forcibly stop unrelated or shared services. Confirm that the previous listener has exited. In a dedicated PowerShell window, start the approved executable with a process-local binding:

```powershell
$env:OLLAMA_HOST = "127.0.0.1:11434"
& "$env:LOCALAPPDATA\Programs\Ollama\ollama.exe" serve
```

Use the actual approved executable path if installed elsewhere. Keep this window open. In a second PowerShell window verify:

```powershell
Get-NetTCPConnection -LocalPort 11434 -State Listen |
    Format-Table LocalAddress, LocalPort, State, OwningProcess
```

Expected: 127.0.0.1, port 11434, Listen, one owner. This temporary binding does not modify user or machine environment variables. Do not change firewall or antivirus settings. If the required binding cannot be established, stop the optional AI setup.

## 7. Activate a dataset before checking AI readiness

Launch through the native launcher from the second PowerShell window using the configuration from step 4. Activate G02 or G02-VAR-01 in Datasets **before** running Environment Check in Settings. The full model preflight is tied to an active dataset session. Name/digest metadata alone does not enable SMITH.

Wait for the applicable checks to complete. Gemma 4 should show Ready and SMITH ready. Preparation can use substantial RAM/VRAM and initial loading time. Current residency and historical preparation are distinct from readiness; readiness itself does not authorize an investigation.

For a blocked check, expand Identity details and Latest model verification diagnostic (when available). See [Troubleshooting](TROUBLESHOOTING.md#optional-ai-preflight). Do not bypass any gate.

## 8. Smoke checks

In Ask SMITH, use the following exact English questions:

- Describe the recorded attributes of TASK-0000.
- Show outgoing recorded connections of TASK-0000.

| Expected recorded evidence | G02 | G02-VAR-01 |
|---|---|---|
| Task name | SyntheticTask | VarTaskPrimary |
| State | Ready | Disabled |
| Trigger count | 1 | 3 |
| Outgoing HAS_ACTION relationships | 1 | 2 |

Inspect supporting evidence, execution details and the separate coverage metrics. The maintainer observed successful execution of both questions on the publicly downloaded v0.1.0 package on a physical Windows PC after configuring the paths, isolated Python dependencies and loopback listener (VAR: 9/9 claims and answer coverage, 7/9 narrative coverage for properties; 2/2 for all three metrics on outgoing relationships). These are manual UI observations, not a new complete qualification or a pristine-machine installation test.

This Research Preview supports only these synthetic datasets. It provides no
malware verdict and makes no production-readiness or arbitrary-dataset claim.
Close normally. Never disable Windows protections to run an unsigned executable.
Read the licenses included in `candidate/licenses/`.
