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

## Extract and configure

Extract the complete verified ZIP to a normal local folder. Run `Launch-WinPersistScope.exe` as a standard Windows user using the configuration described below. Keep the launcher files and `candidate/` together.

Provision the approved prerequisites separately: .NET Desktop Runtime 10.0.16
x64 (including .NET Core Runtime 10.0.16), Python 3.13.0 for SMITH, Python 3.14.0
for workspace operations, and Relate 1.2.0. The exact runtimes and executable
identities are checked by the launcher/application. Optional local AI requires
Ollama 0.40.2 and the approved `gemma4:e4b-it-q4_K_M` model identity. Model weights
and external runtimes are not included in this archive.

Copy `runtime-paths.example.json` to a local configuration outside `candidate/`.
Set `smithPython`, `workspacePython`, `relate`, `dotnetRoot` and `stateRoot` to
the actual local paths. Keep writable state outside the entire extracted package.
Launch with `Launch-WinPersistScope.exe --runtime-config <configuration-path>`.

`--verify-envelope-only` checks package bytes and exact payload membership.
`--validate-only --runtime-config <configuration-path>` additionally checks
prerequisite paths and versions without starting the application.

Choose G02 or G02-VAR-01 in Datasets. Guided is available only on G02. To use
SMITH, explicitly check the local environment and wait for strict model/runtime
admission. Readiness does not authorize an investigation. Preparation may use
local RAM/VRAM; it does not install the model or issue an investigation grant.

This Research Preview supports only these synthetic datasets. It provides no
malware verdict and makes no production-readiness or arbitrary-dataset claim.
Close normally. Never disable Windows protections to run an unsigned executable.
Read the licenses included in `candidate/licenses/`.
