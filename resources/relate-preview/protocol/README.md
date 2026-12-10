# Bridge protocol 0.1 — schema candidate

Status: DRAFT_REFINED / SCHEMA_TESTED_OFFLINE / NO_RUNTIME_BRIDGE_QUALIFICATION.
Reviewed requirements: [research checkpoint](https://github.com/Lukskywalkerman/WinPersistScope/issues/43#issuecomment-6967192845).
Dialect: [JSON Schema Draft 2020-12](https://json-schema.org/draft/2020-12/json-schema-core).

`request.schema.json` and `response.schema.json` are closed, discriminated envelopes for the four operations. `messageType` distinguishes request and response; `operation` and response `status` select the shape. Only S01–S09 is accepted in Guided Investigation; free text, Rxx and user-supplied queries/paths/model names are absent.

This schema candidate supersedes the illustrative JSON in the initial handoff. It is not yet a running stdin/stdout bridge. `qualification/build_schema.py` reproducibly generates both schemas. `qualification/protocol_validation.py` exercises strict UTF-8/duplicate rejection, limits and cross-field checks offline, using jsonschema only as a qualification dependency. The frozen agent keeps its original dependencies. No network schema references are resolved by the tests.

COMPLETE preflight/import/get_evidence have operation-specific results without investigative terminal state. REJECTED invalid requests can echo null requestId/intent/authorization. FAILED, CANCELLED and STOP_UNCONFIRMED expose no result/conclusion. Guided COMPLETE requires typed live actions, captured rows/hashes, model selection trace, explicit evidence kind, G03 state valid for selected Sxx, upstream exit 0/top-level PASS and final guard attestations. A structurally valid envelope is not proof of any of those assertions.

All data objects are bounded and reject unexpected fields. Row keys are bounded query-data fields; their primitive values are inert. Row canonicalization follows E (`sort_keys=True`, compact separators, `ensure_ascii=False`), with nonfinite numbers additionally refused by the transport. An authorized LIMIT slice is not technical truncation: retain exact canonical rows and state SUPPORTED_WITH_TRUNCATION; never change the full count to the visible row count.

Authorization binding records requestId, operation, contractId, corpus, snapshot ID/hash, catalog/manifest SHA, active revision and issue/expiry time. Host ledger validation is mandatory before any action: compare to trusted selection, validate one use/expiration, invalidate on snapshot/revision switch, serialize import/investigate and validate again at consumption, renderer and get_evidence. The request cannot grant itself permission. Ledger, concurrency, genuine pointer resolution and lifecycle remain unimplemented gates; tests of shape/cross-field consistency do not qualify them. Import binds to the host's previous active revision (an explicitly defined empty revision for first import); publication is separately atomic and conditional on that revision still matching.

Documentary evidence requires manifest-bound source document hash and genuinely resolved JSON Pointer. Structural evidence has snapshot/query/row hashes and cannot claim documentary origin. MissingProvenance preserves absence. `/G02` references need a separately manifested supplemental document; no invented JSON Pointer and no pointers taken from a renderer oracle. Live captured rows must be copies of the actual verified backend return and released only after final guards. Frozen E currently retains row hashes/pointers in its report; capture adapter remains a separate pending qualification.

Private RE-06 research vectors are consumed only by `qualification/tests/test_renderer_research_vectors.py` via WPS_RE06_VECTORS and a pinned digest. Nine positives and fifteen negatives are registered as NOT_RUN until renderer exists. Their contents are not copied into runtime/package or used as answers. G03's frozen known-fixture reference comparisons remain as documented in the laboratory; no claim of oracle-independent generalization is made.

Reproduce schema checks from worktree root:

```powershell
py -3.14 -B relate-preview/qualification/build_schema.py
$env:WPS_RE06_VECTORS = '<private-research-vectors.json>'
py -3.14 -B -m unittest discover -s relate-preview/qualification/tests -v
```

No installation is performed by these commands. `requirements-qualification.txt` records versions observed in this run; qualify any new environment separately. Do not interpret skipped renderer cases or schema validation as RE-06/RE-07 PASS. No agent was rewritten in C# and no frozen lab file was edited.

## Admission component — 2026-11-18

`../bridge/admission.py` now implements a trusted-host, in-process ledger. It issues schema-compatible requests only after explicit Sxx selection and enforces one-use/deadline/snapshot bindings, local serialization and cancellation state. This supersedes the earlier statement that the ledger is entirely absent; it does not qualify an actual IPC host, WPF, subprocess termination, cross-process mutex, initial empty snapshot or renderer. Operation outcomes remain trusted internal host inputs, not claims accepted from the wire. See the [qualification record](../../docs/relate-edition/ADMISSION-QUALIFICATION-2026-11-18.md).
