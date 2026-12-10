# Troubleshooting

For a package-integrity error, retain the message and compare the release ZIP
checksum. Do not edit manifests, add dependencies under `candidate/`, or bypass
the launcher. Re-extract the verified archive into a new local folder.

For missing prerequisites, inspect the local configuration described in SETUP.md.
The approved versions and hashes are exact; a different runtime is not admitted.
The application does not silently install runtimes or download model weights.

SMITH readiness and model residency are separate observations. Residency may
expire without proving that the model was unloaded. Refresh the explicit
environment check to obtain a current observation. A successful check does not
grant investigation authorization or guarantee answer coverage.

For a technical investigation failure, retain the original receipt and transport
diagnostics. Do not reinterpret it as a semantic conclusion. Evidence Explorer
distinguishes original receipts from UI diagnostic exports.

The Organic layout respects the Windows animation preference as well as Reduce
motion. Disabled Windows animations can pause attraction even when Reduce motion
is unchecked. Structural exploration and graph context are not answer evidence.

## Windows SmartScreen and security blocks

On first launch, Microsoft Defender SmartScreen may warn that the launcher is an unrecognized application with an unknown publisher. This was observed on the maintainer's PC with the published v0.1.0 package. The warning alone is not a specific malware detection, and a matching checksum does not guarantee software safety.

Confirm the download source and [verify the ZIP checksum](SETUP.md#verify-the-download) before considering execution. Follow the [first-launch guidance](SETUP.md#windows-smartscreen--first-launch). If the hash differs, the source is not trusted, a malware detection occurs, or Windows or organizational policy blocks execution, stop and retain the message. Consult your administrator or security team where appropriate. Do not disable execution policy, reputation checks, antivirus or other protections.


## Launcher does not open or reports missing configuration

Check that .NET Desktop Runtime 10.0.16 x64 is installed before launching. Use PowerShell in the extracted folder to retain launcher diagnostics. Missing runtime-paths.local.json means local configuration is absent, not that the package is corrupt. Follow [the configuration and validation steps](SETUP.md#4-extract-and-create-the-local-configuration).

## Optional AI preflight

Activate a supported dataset before running Environment Check. If the model name and digest match but SMITH is unavailable, expand Identity details and Latest model verification diagnostic. A missing active dataset can prevent full preflight execution and diagnostic creation.

For PORTABILITY_DAEMON_LISTENER_AMBIGUOUS, inspect the actual listener:

```powershell
Get-NetTCPConnection -LocalPort 11434 -State Listen
netstat -ano -p tcp | Select-String ":11434"
```

The frozen verifier requires a unique owner of the exact IPv4 loopback listener 127.0.0.1:11434. The error can mean zero or multiple matching owners. On the maintainer's physical PC a wildcard listener was observed; the full preflight succeeded after normal shutdown of the existing server and an explicit process-local loopback start. Follow [the optional AI setup](SETUP.md#6-optional-ai-ollama-and-gemma-4). Preserve shared services and do not weaken the verifier.

If the check still fails, retain the latest diagnostic and inspect the model-preflight-observations.jsonl files under your configured stateRoot. Do not publish private paths or raw diagnostic content without reviewing them. Do not reinstall, re-tag or modify the model simply because metadata and full preflight differ.
