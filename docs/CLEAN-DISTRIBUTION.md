# Portable distribution architecture

The source tree uses `src/App`, `src/Desktop.Domain` and `src/Launcher`.
Canonical operational data lives in `resources/contracts`, the two supported
database directories in `resources/datasets`, and the extracted, pinned
supervisor in `resources/engine`. Python transport, admission and model identity
components remain under `resources/relate-preview`.

The portable archive is a GitHub Release asset. It is excluded from Git history.
The launcher checks the complete payload manifest, exact membership and hashes.
External Python, Relate, .NET and Ollama versions remain independently provisioned;
the archive contains no model weights or external runtime installers.

There are exactly two persistent database files, one for G02 and one for
G02-VAR-01. Neither database identity nor its snapshot or documentary manifest
identity changes when paths are projected into the clean distribution.

The Guided provenance contract `wps.canonical-dataset-reference/1` compares the
staged G02 database with the canonical admitted G02 database. The legacy field
names `originalSha256Before` and `originalSha256After` identify that canonical
reference under this explicit contract. They no longer describe the historical
LAB002 database. Both hashes are computed from actual bytes at execution time.
Reference/working-file aliasing and changed bytes are rejected.

Extracted supervisor modules and their query resources retain their upstream
pins. `resources/engine/PROVENANCE.json` inventories the extracted files.
Historical experiment trees, laboratory documents, test fixtures and G01
databases are not required by the operational distribution.

Agent SMITH remains experimental. Readiness, authorization, evidence validation
and answer coverage are separate checks. Production use and arbitrary dataset
generalization remain outside the qualified scope.
