# Reviewed source build inputs

Windows x64, .NET SDK 10.0.404. External execution prerequisites remain independently acquired. From this directory:

    dotnet restore src/App/Windows.App.PublicBuild.csproj --configfile NuGet.Config
    dotnet build src/App/Windows.App.PublicBuild.csproj --no-restore -c Debug -o build

The approved Microsoft.Msagl 1.1.6 binary is a local reference in src/lib with its MIT notice retained. Embedded resources and both admitted synthetic datasets are included under resources; reviewed build-only inputs live under src/BuildInputs. The project MIT license does not replace component licenses. This build produces application output, not the governed distribution envelope. Final launcher binding and manifests must be generated for every new payload. Do not replace the published application DLL with a local rebuild without creating and validating a new identity.

The application builds Desktop.Domain from src/Desktop.Domain. See docs/CLEAN-DISTRIBUTION.md for the resource closure and explicit canonical-dataset reference contract. Local builds have their own binary and package identities.

The launcher source in src/Launcher/ is bound to the published payload manifest and exact member count. Its native publish requires the exact Microsoft.NETCore.App.Host.win-x64 10.0.16 build pack, independently acquired under its own terms. The application source uses the reviewed local MSAGL reference. Every new payload requires regenerated manifests and launcher bindings; local builds do not replace a distributed qualified payload.

The application build explicitly copies the reviewed runtimeconfig from BuildInputs after compilation, preserving .NET10.0.16 and RollForward Disable. This avoids mistaking an SDK-generated default configuration for the reviewed execution contract. Verify it against the distribution manifest. For an independently acquired exact10.0.16 apphost pack, native launcher compilation uses its supplied Launcher.csproj; no third-party runtime is included by copying this source tree.
