# WinPersistScope Relate Edition — Relate Capability Utilization Matrix

[Architecture](README.md) · [How we use Relate](HOW-WE-USE-RELATE.md)

English condensed edition of the [historical capability inventory](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/d3db236393cae00251dd0e6143ef4129cc105b53243883db502aba2dac64c6db/docs/relate-edition/RELATE-CAPABILITY-UTILIZATION-MATRIX.md), revision 0.11.0, dated December 2, 2026. Reference engine: Relate 1.2.0 (1.0.1 retained as a historical laboratory baseline). Original reference corpus: G02, 51 nodes and 47 relationships; the integrated preview also admits G02-VAR-01, 62 nodes and 59 relationships.

## 1. Objective and methodology

This matrix distinguishes native Relate capabilities, WinPersistScope application contributions, visual features and future research. It is a documentary inventory, not a new runtime audit or release qualification.

- Availability in Relate does not imply adoption or production qualification.
- Local executions, offline tests, documentary observations and proposals remain distinct.
- Overlapping test counts must not be added; final pipeline correctness is not model accuracy.
- No overall percentage of Relate utilization is claimed.
- Read-only operation, authorization and evidence contracts remain mandatory. LAB-005 generalization remains NOT_RUN.

**Utilization:** USED = documented use; EXPERIMENTAL = bounded candidate implementation or exercise; NOT_USED = documented exclusion; NOT_IDENTIFIED = insufficient evidence in the review, not proof of absence; PROPOSED = no demonstrated implementation.

**Evidence:** LIVE_LOCAL = recorded local execution; OFFLINE = test or replay without corresponding live execution; DOC = documentary record; NOT_RUN = test not performed; UNKNOWN = unavailable information. PASS applies only to the cited test.

**Priority:** P1 = high research interest; P2 = later opportunity; P3 = optional exploration. Priorities are proposals, not delivery commitments.

## 2. Native Relate capabilities used

| ID | Capability | WPS application | Utilization / evidence | Boundary | Source |
|---|---|---|---|---|---|
| REL-01 | Embedded graph database engine | Local graph engine | USED / LIVE_LOCAL | CLI/Python bridge, not in-process .NET embedding | E01,E02 |
| REL-02 | Local `.rl` graph store | Local investigation snapshots | USED / LIVE_LOCAL | Synthetic databases; directory-store migration unqualified | E01,E02 |
| REL-03 | Property graph model | Connected entities and evidence | USED / LIVE_LOCAL | Bounded schema and corpus | E01,E03 |
| REL-04 | Node labels | Classification and structural context | USED / LIVE_LOCAL | Arbitrary schemas not established | E03,E04 |
| REL-05 | Node properties | Recorded attributes and metadata | USED / LIVE_LOCAL | Recorded values are not independent verification | E03,E04 |
| REL-06 | Relationship types | Connection semantics | USED / LIVE_LOCAL | Types defined by dataset contract | E03,E04 |
| REL-07 | Directed relationships | IN/OUT/BOTH navigation and interpretation | USED / LIVE_LOCAL | Stored direction differs from model inference; NL filtering on host | E03,E04 |
| REL-08 | Cypher query engine | Bounded evidence queries | USED / LIVE_LOCAL | No unrestricted LLM-generated Cypher | E01,E04 |
| REL-09 | Graph pattern matching | Relational structure investigation | USED / DOC + guided local trials | Approved patterns/templates; exact syntax audit pending | E01,E06 |
| REL-10 | Multi-hop traversal | Bounded paths in guided contracts | USED / DOC + guided local trials | NL-001 remains one hop; no arbitrary NL multi-hop traversal | E01,E04,E06 |
| REL-11 | Cycle exploration | Closed-path investigation | EXPERIMENTAL / DOC + OFFLINE | Distinguish closed cycles from open prefixes; G02-specific sufficiency | E06 |
| REL-12 | Graph construction / import | Reconstruction from validated corpora | USED / LIVE_LOCAL | LAB-002 28/28 and G02 51/47; no arbitrary real-data import claim | E01,E02 |
| REL-13 | Graph data retrieval | Nodes, edges and properties | USED / LIVE_LOCAL | Historical NL technical reads capped at 64 nodes and 64 edges; host filtering, up to 32 facts | E04 |
| REL-14 | Relate CLI | Bridge operational interface | USED / LIVE_LOCAL | Pinned 1.2.0; native .NET integration not adopted | E01,E02 |
| REL-15 | Local store reopening | Reuse of local databases and snapshots | USED / DOC + local trials | Crash recovery, migration and concurrency not qualified | E01,E02 |

## 3. WinPersistScope capabilities built on Relate

| ID | Capability | Relate role | Utilization / evidence | Boundary | Source |
|---|---|---|---|---|---|
| WPS-REL-01 | Evidence Graph | Data from synthetic snapshots | USED / LIVE_LOCAL | Derived graph, not a malware verdict | E01,E03 |
| WPS-REL-02 | Governed Query Templates | Execution of bounded queries | USED / LIVE_LOCAL | Approved catalog and scope | E01,E04 |
| WPS-REL-03 | Evidence Binding | Retrieved rows bound to snapshot | USED / LIVE_LOCAL | Local identity and hashes, not independent authenticity | E01,E05 |
| WPS-REL-04 | Evidence Provenance | Recorded locators | USED / LIVE_LOCAL | Not reopening or authenticating original documents | E04,E05 |
| WPS-REL-05 | Conflict Investigation | Retrieval of opposing observations | USED / LIVE_LOCAL | Requires identity and context; visual halos alone are not proof | E03,E04,E06 |
| WPS-REL-06 | Snapshot Integrity | Database and read verification | USED / LIVE_LOCAL | WPS host controls, not a native Relate cryptographic guarantee | E01,E04,E05 |
| WPS-REL-07 | Guided Investigation | Historical guided retrieval with Gemma 3 | USED / LIVE_LOCAL | Nine supervised contracts; not autonomous agency | E01 |
| WPS-REL-08 | Natural Language Planning | Graph context for Gemma 4 | EXPERIMENTAL / LIVE_LOCAL | R1.4: 31/32 final DEV decisions; no retrieval in that test | E04,E08 |
| WPS-REL-09 | Governed Agent Execution | Retrieval after historical review/consent | EXPERIMENTAL / LIVE_LOCAL | Historical manual protocol; no execution of CLARIFY | E04 |
| WPS-REL-10 | Grounded Response Generation | Admitted facts and typed answers | EXPERIMENTAL / LIVE_LOCAL | S03 vertical and bounded NL examples; no global qualification | E04,E05 |
| WPS-REL-11 | Answer Sufficiency | Evidence for question obligations | EXPERIMENTAL / OFFLINE + LIVE_LOCAL S03 | G02-specific candidate guard; general NL remains unqualified experimental | E05,E06 |
| WPS-REL-12 | Graph Context Extraction | Labels, keys, IDs and directional patterns | EXPERIMENTAL / DOC + LIVE_LOCAL | Derived from admitted index; known G02 dependencies | E04,E06 |
| WPS-REL-13 | Local-first architecture | Local engine and local Ollama | USED / LIVE_LOCAL | Disconnected-network VM trial and complete distribution qualification not established | E01,E02,E03 |

The historical Gemma 3 and manual-consent observations above are not the current product workflow. See [How we use Relate](HOW-WE-USE-RELATE.md) for the integrated preview, including deterministic Guided investigation and optional Gemma 4 under governed read-only execution.

## 4. Visual and interaction layer — not native Relate features

These are WPF/MSAGL/application contributions. Visual harness results do not qualify the database or agent.

| ID | Capability | Implementation / boundary | Initial evidence |
|---|---|---|---|
| VIS-01 | Organic graph layout | MSAGL/WPF | E02,E07 |
| VIS-02 | Hierarchical graph layout | MSAGL/WPF; layers do not imply causality | E02,E07 |
| VIS-03 | Radial graph layout | WPF; rings based on undirected hops | E02,E07 |
| VIS-04 | Progressive graph exploration | Expansion of loaded graph; no engine query on each click | E02,E07 |
| VIS-05 | Ghosted Frontier | Dashed visual context | E02,E07 |
| VIS-06 | Structural Groups | Visual structural grouping | E07 |
| VIS-07 | Conflict node highlighting | Context/opposing observations, not a verdict | E03,E04,E07 |
| VIS-08 | Evidence highlighting | Returned IDs and admitted pointers remain distinct | E02,E03 |
| VIS-09 | Investigation Focus | Visual focus without extending query authority | E02 |
| VIS-10 | Floating graph toolbar | Zoom, fit, reset, expand/restore | E02,E07 |
| VIS-11 | Dynamic graph motion | Incremental solver and motion controls | E02,E07 |
| VIS-12 | Node & relationship inspection | Inspection of snapshot data | E02,E03 |
| VIS-13 | Graph canvas themes | WPF presentation | E07 |

## 5. Capabilities for future investigation

The following candidates require version-specific verification. Rolling upstream documentation is not evidence of availability in Relate 1.2.0.

| ID | Candidate capability | Current use | WPS interest | Priority | Next verification |
|---|---|---|---|---|---|
| FUT-01 | Vector search | NOT_IDENTIFIED | Semantic context/evidence selection | P1 | Official guide, version, index, metrics |
| FUT-02 | Full-text search | NOT_IDENTIFIED | Lexical retrieval of entities and properties | P1 | Syntax, fields, behavior |
| FUT-03 | Hybrid search | NOT_IDENTIFIED | Lexical/vector combination | P1 | Ranking, bounds, comparative evaluation |
| FUT-04 | Vector embeddings | NOT_IDENTIFIED | Context and query representations | P1 | Types, dimensions, cost, compatibility |
| FUT-05 | Graph-based agent memory | NOT_IDENTIFIED | Reusable knowledge, provenance, governed memory | P1 | Separate memory from evidence and consent |
| FUT-06 | Dynamic text-to-Cypher | NOT_USED in NL-001 | Supervised NL-002 | P1 | Grammar, allowlist, authorization, limits; no unrestricted Cypher |
| FUT-07 | Native .NET embedding | NOT_RUN | Future WPF integration | P1 | Supported client, licenses, contract equivalence |
| FUT-08 | Logical graph size limit | NOT_IDENTIFIED | Logical growth control | P1 | Sizing guide, CLI/env options, effective version |
| FUT-09 | Memory sizing & capacity | NOT_RUN as benchmark | Preflight and sizing | P1 | Logical size, opening peak, RSS/working set |
| FUT-10 | Multi-process store access | NOT_RUN in full | Component concurrency | P1 | Locks, readers/writers, lifecycle |
| FUT-11 | Crash & recovery | NOT_RUN as full qualification | Integrity and recovery | P1 | Isolated interruption/reopening trials |
| FUT-12 | Large graph scalability | NOT_RUN | Investigation at scale | P1 | Separate benchmark, controlled sizes/topologies |
| FUT-13 | Native schema discovery | EXPERIMENTAL / LIVE_LOCAL (R1.8A) | Portable structural context | P1 | E09,E10: 87/38/14 rows; offline reconciliation; R1.8B enrichment NO_GO, not adopted |
| FUT-14 | Cypher parameter binding | NOT_IDENTIFIED | Typed parameters for authorized queries | P1 | O03,O13: CLI --param and 1.2.0 contract |
| FUT-15 | Query plan diagnostics | NOT_IDENTIFIED | EXPLAIN, notifications, plan diagnostics | P1 | O03,O13: EXPLAIN is not a safety barrier |
| FUT-16 | Safe mode | NOT_IDENTIFIED | Defense in depth | P1 | O05: --safe with read-only; not equivalent |
| FUT-17 | Ontology Graph Spec | PROPOSED | Explicit dataset semantics and constraints | P1 | O10: preview version, syntax, compatibility |
| FUT-18 | MCP server | NOT_IDENTIFIED | Alternative governed transport | P1 | O14: read-only tools and WPS gateway |
| FUT-19 | Agent skills | NOT_IDENTIFIED | Developer-agent references | P2 | O15: content, version, license; no wholesale context injection |
| FUT-20 | Tool-call provenance graph | PROPOSED | Audit Graph separate from Evidence Graph | P2 | O11: derive from admitted receipts, preserve originals |
| FUT-21 | Agent trajectory timeline | PROPOSED | Observable operation trail | P2 | O12: order, states, tokens, failures; not internal reasoning |
| FUT-22 | Diffable graph memory | PROPOSED | Readable synthetic snapshot versions | P2 | O16: compatible JSON snapshot, privacy, logical equivalence |
| FUT-23 | Native CLI telemetry | NOT_IDENTIFIED | Envelope, timings, columnTypes, notifications, planCache | P1 | O13: output schema and pinned version |
| FUT-24 | Result truncation governance | EXPERIMENTAL / DOC + bounded LIVE_LOCAL | Detect partial coverage even with exit 0 | P1 | E09,E10: native extraction cap 256; general row-cap/envelope qualification NOT_RUN |
| FUT-25 | Graph integrity CI | PROPOSED | Deterministic gates without inference | P2 | O17: pinning, integrity, identity, schema, provenance, regression, access |
| FUT-26 | Native clone / backup | NOT_IDENTIFIED | Verifiable recovery-test copies | P2 | O05,O08: behavior, version, integrity |

## 6. Future roadmap

After the hackathon, research will focus on hybrid retrieval, native .NET integration, governed agent memory, graph analytics, and scalable resource management. Other proposed directions include temporal evidence, security ontology, endpoint digital-twin concepts, Unicode identity inspection, supply-chain context, and an independent investigation audit graph. These are research directions, not implemented features or delivery commitments.

Native schema discovery was experimentally exercised, but R1.8B enrichment was rejected: final decisions declined from 7/10 to 6/10 in the recorded comparison. No retrieval was performed in that experiment. The original negative result is retained; structural context is not a guarantee of semantic understanding.

Future work must distinguish database result truncation, model context saturation and insufficient evidence. Graph connectivity, centrality and textual similarity do not establish maliciousness or exploitability. Memory and audit records must remain distinct from admitted evidence, with explicit provenance, authority, retention and review.

## Evidence and references

E01–E18 and O01–O20 identify historical evidence and upstream references in the [original evidence register](https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/d3db236393cae00251dd0e6143ef4129cc105b53243883db502aba2dac64c6db/docs/relate-edition/RELATE-CAPABILITY-UTILIZATION-MATRIX.md#10-evidence-register). Some underlying records are private or were not independently re-executed; this condensed edition does not assert public reproducibility of every historical experiment.

Official starting points: [Relate documentation](https://relatedb.ai/docs/) · [Relate 1.2.0 release](https://github.com/relatedb/relate/releases/tag/v1.2.0) · [Sizing and memory](https://relatedb.ai/docs/guides/operate/sizing-and-memory/).

The 67 identifiers in sections 2–5 are inventory entries, not 67 implemented features. Experimental states and future candidates are not production claims.
