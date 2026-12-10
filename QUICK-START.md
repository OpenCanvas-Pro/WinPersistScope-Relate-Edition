# Quick Start

Download `WinPersistScope-Relate-Edition-v0.1.0.zip` and `SHA256SUMS` from the [official GitHub Release](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/releases/tag/v0.1.0-relate). Before extraction, [verify the ZIP checksum](docs/SETUP.md#verify-the-download).

> [!NOTE]
> Windows SmartScreen may warn about an unrecognized application on first launch. See [first-launch guidance](docs/SETUP.md#windows-smartscreen--first-launch). Do not disable security controls; stop if the package cannot be verified or execution is prohibited by your security policy.

Extract to a short local folder, for example C:\WPS\Relate. This is portable extraction, not an installer. Use a separate short writable state directory. General long-path support is not established; the clean layout reduces path depth without asserting unrestricted Windows long-path support.

Supply exact external prerequisites: .NET Desktop Runtime10.0.16 x64; Python3.13.0 for SMITH and3.14.0 for workspace operations; Relate1.2.0; optional Ollama0.40.2 with the approved Gemma4 E4B identity. Follow [portable setup](docs/SETUP.md); do not substitute newer versions or re-tag a different model. The launcher enforces RollForward Disable.

Copy runtime-paths.example.json outside the extraction folder, set the explicit approved executable paths and a separate stateRoot, then run Launch-WinPersistScope.exe --runtime-config <absolute-config-path>. Keep payload files unchanged.

Activate G02 in Datasets. Explore graphs without AI. Guided is available only on G02. For optional SMITH, start the retained Ollama runtime under your own standard account and use Settings to check identities and readiness. Preparation can use substantial disk/RAM/CPU and introduce initial loading time; no minimum hardware or latency is claimed. The retained test VM was serviced Windows, four vCPU and fixed16GiB, not a pristine installation.

Close normally before removal. Preserve wanted evidence, then remove only your extraction and selected state directories. Do not remove external/shared dependencies or models as part of portable removal.
