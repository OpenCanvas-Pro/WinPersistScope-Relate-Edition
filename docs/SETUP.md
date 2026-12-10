# Portable setup

Extract the complete release ZIP to a normal local folder and compare its SHA-256
with the separate release checksum. Run `Launch-WinPersistScope.exe` as a standard
Windows user. Keep the launcher files and `candidate/` together.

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
