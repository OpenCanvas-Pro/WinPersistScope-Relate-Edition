# Quick Start

Download `WinPersistScope-Relate-Edition-v0.1.0.zip` and `SHA256SUMS` from the [official GitHub Release](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/releases/tag/v0.1.0-relate). Before extraction, [verify the ZIP checksum](docs/SETUP.md#verify-the-download).

> [!NOTE]
> Windows SmartScreen may warn about an unrecognized application on first launch. See [first-launch guidance](docs/SETUP.md#windows-smartscreen--first-launch). Do not disable security controls; stop if the package cannot be verified or execution is prohibited by your security policy.

Extract to a short local folder, for example C:\WPS\Relate. This is portable extraction, not an installer. Use a separate short writable state directory. General long-path support is not established; the clean layout reduces path depth without asserting unrestricted Windows long-path support.

Follow the [step-by-step portable setup](docs/SETUP.md#1-install-the-exact-external-prerequisites-before-launching) in order:

1. Install .NET Desktop Runtime 10.0.16 x64, Python 3.13.0 and 3.14.0, and Relate 1.2.0.
2. Locate the actual executables and prepare the isolated Python dependencies.
3. Create runtime-paths.local.json with PowerShell and a separate writable state directory.
4. Validate the package and prerequisites, then run the native launcher.
5. Activate G02 and explore or run Guided without AI.
6. For optional SMITH, configure Ollama 0.40.2 and the approved Gemma 4 identity, verify the IPv4 loopback listener at 127.0.0.1:11434, then check Settings with a dataset active.

The full guide includes copyable commands, expected outcomes and troubleshooting. No installation duration or minimum hardware specification is claimed. The tested VM was serviced Windows with four vCPUs and fixed 16 GiB RAM, not a pristine installation.

Close normally before removal. Preserve wanted evidence, then remove only your extraction and selected state directories. Do not remove external/shared dependencies or models as part of portable removal.
