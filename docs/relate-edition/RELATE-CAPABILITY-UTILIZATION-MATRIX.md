# WinPersistScope Relate Edition — Relate Capability Utilization Matrix

| Metadado | Valor |
|---|---|
| Documento | `RELATE-CAPABILITY-UTILIZATION-MATRIX.md` |
| Revisão | 0.11.0 |
| Data de referência | 2026-12-02 |
| Natureza | Inventário técnico vivo / revisão documental preliminar |
| Projeto | WinPersistScope — Relate Edition |
| Branch de referência | `experimental/relate-edition-integration` |
| Engine principal | Relate 1.2.0; 1.0.1 preservado como baseline histórica de laboratórios |
| Corpus de referência | G02/G2 sintético: 51 nós, 47 relações |
| Estado | `DOCUMENTARY_INVENTORY / EXPERIMENTAL / NO_RELEASE_AUTHORIZATION` |
| Destino futuro | Documentação do projeto e seção pública do README do hackathon |

> Este documento registra capacidades, evidências e oportunidades. Não constitui autorização de implementação, promoção de baseline, release ou alteração de escopo. A revisão inicial deriva dos registros técnicos consultados, não de auditoria exaustiva do código ou de novas execuções.

## 1. Objetivo e método

Manter uma matriz cumulativa de como o WinPersistScope utiliza o Relate, distinguir capacidades nativas do engine das contribuições próprias do WPS e identificar recursos adicionais a pesquisar. A matriz deve servir tanto à tomada de decisão arquitetural quanto à comunicação verificável com os jurados do hackathon.

Princípios:

- Disponibilidade no Relate não significa adoção pelo WPS; adoção não significa qualificação de produção.
- Separar execução real, replay offline, testes simulados, revisão documental e propostas.
- Preservar evidências históricas, versões, limites e identificadores estáveis.
- Não somar contagens de suítes sobrepostas nem inferir precisão do modelo a partir da taxa final do pipeline.
- Não usar porcentagem global de aproveitamento do Relate enquanto o catálogo oficial não estiver integralmente inventariado e seu denominador definido.
- Manter o Core read-only, consentimento humano e contratos de segurança; não ampliar a autoridade do agente em função de uma capacidade disponível no banco.
- Generalização LAB-005 permanece `NOT_RUN`; acoplamentos conhecidos ao G02 devem ser documentados e não removidos por relaxamento de controles.

### 1.1 Convenções

**Utilização:** `USED` = uso documentado; `EXPERIMENTAL` = candidato implementado/exercitado em escopo delimitado; `NOT_USED` = exclusão explicitamente documentada; `NOT_IDENTIFIED` = ausência de evidência suficiente nesta revisão (não prova ausência no código); `PROPOSED` = ideia sem implementação demonstrada.

**Evidência:** `LIVE_LOCAL` = execução real local registrada; `OFFLINE` = testes/replay sem execução real correspondente; `DOC` = registro documental; `NOT_RUN` = ensaio específico não executado; `UNKNOWN` = informação indisponível. PASS refere-se somente ao ensaio e escopo citados. Nenhum estado equivale automaticamente a GO de produção.

**Prioridade:** P1 = pesquisa de interesse alto; P2 = oportunidade posterior; P3 = exploração opcional. São prioridades propostas, não compromissos de versão/prazo.

## 2. Capacidades nativas utilizadas

| ID | Capacidade | Aplicação no WPS | Utilização / evidência | Limite ou ressalva | Fonte |
|---|---|---|---|---|---|
| REL-01 | Embedded graph database engine | Engine de grafos local | USED / LIVE_LOCAL | Integração via CLI/bridge Python; não confundir com biblioteca nativa in-process .NET | E01,E02 |
| REL-02 | Local `.rl` graph store | Snapshots locais de investigação | USED / LIVE_LOCAL | Bancos sintéticos; migração de directory stores não qualificada | E01,E02 |
| REL-03 | Property graph model | Entidades e evidências conectadas | USED / LIVE_LOCAL | Schema e corpus atualmente delimitados | E01,E03 |
| REL-04 | Node labels | Classificação e contexto estrutural | USED / LIVE_LOCAL | Não implica suporte a schemas arbitrários | E03,E04 |
| REL-05 | Node properties | Atributos e metadados registrados | USED / LIVE_LOCAL | Valores registrados não constituem verificação independente do fato | E03,E04 |
| REL-06 | Relationship types | Semântica das conexões | USED / LIVE_LOCAL | Tipos definidos pelo contrato do dataset | E03,E04 |
| REL-07 | Directed relationships | Navegação e interpretação IN/OUT/BOTH | USED / LIVE_LOCAL | Direção armazenada distinta da direção inferida pelo modelo; filtragem NL no host | E03,E04 |
| REL-08 | Cypher query engine | Consultas delimitadas de evidências | USED / LIVE_LOCAL | Sem Cypher livre gerado pelo LLM | E01,E04 |
| REL-09 | Graph pattern matching | Investigação de estruturas relacionais | USED / DOC + ensaios locais guiados | Escopo de padrões e templates aprovados; auditar sintaxe exata posteriormente | E01,E06 |
| REL-10 | Multi-hop traversal | Caminhos delimitados nos contratos guiados | USED / DOC + ensaios locais guiados | NL-001 atual de um salto; não implica traversal NL multi-hop arbitrário | E01,E04,E06 |
| REL-11 | Cycle exploration | Investigação de caminhos fechados | EXPERIMENTAL / DOC + OFFLINE | Distinguir ciclo fechado de prefixo aberto; suficiência específica G02 | E06 |
| REL-12 | Graph construction / import | Reconstrução a partir de corpus validado | USED / LIVE_LOCAL | LAB-002 28/28 e G02 51/47; não alegar importação arbitrária de dados reais | E01,E02 |
| REL-13 | Graph data retrieval | Recuperação de nós, arestas e propriedades | USED / LIVE_LOCAL | Leituras técnicas NL limitadas a 64 nós e 64 arestas; filtro host, até 32 fatos | E04 |
| REL-14 | Relate CLI | Interface operacional da bridge | USED / LIVE_LOCAL | Engine pinado em 1.2.0; integração nativa .NET não adotada | E01,E02 |
| REL-15 | Local store reopening | Reutilização de bancos e snapshots locais | USED / DOC + ensaios locais | Não implica recuperação após crash, migração ou concorrência qualificada | E01,E02 |

## 3. Capacidades próprias do WPS construídas sobre o Relate

| ID | Capacidade | Papel do Relate | Utilização / evidência | Limite atual | Fonte |
|---|---|---|---|---|---|
| WPS-REL-01 | Evidence Graph | Dados reais do snapshot sintético | USED / LIVE_LOCAL | Grafo derivado, não veredito de malware | E01,E03 |
| WPS-REL-02 | Governed Query Templates | Execução de consultas previamente delimitadas | USED / LIVE_LOCAL | Catálogo e escopo aprovados | E01,E04 |
| WPS-REL-03 | Evidence Binding | Linhas recuperadas vinculadas ao snapshot | USED / LIVE_LOCAL | Identidade e hashes locais; não autenticidade independente | E01,E05 |
| WPS-REL-04 | Evidence Provenance | Localizadores registrados | USED / LIVE_LOCAL | Não equivale a reabrir/autenticar documento original | E04,E05 |
| WPS-REL-05 | Conflict Investigation | Observações opostas recuperadas | USED / LIVE_LOCAL | Conflito depende de identidade e contexto; halos isolados não são prova | E03,E04,E06 |
| WPS-REL-06 | Snapshot Integrity | Banco e leituras verificados antes/depois | USED / LIVE_LOCAL | Controles do host WPS, não garantia criptográfica nativa do Relate | E01,E04,E05 |
| WPS-REL-07 | Guided Investigation | Recuperação guiada com Gemma 3 | USED / LIVE_LOCAL | Nove contratos supervisionados; não agente autônomo | E01 |
| WPS-REL-08 | Natural Language Planning | Contexto do grafo para Gemma 4 | EXPERIMENTAL / LIVE_LOCAL | R1.4: 31/32 decisões finais DEV; teste não realizou recuperação | E04,E08 |
| WPS-REL-09 | Governed Agent Execution | Recuperação somente após revisão/consentimento | EXPERIMENTAL / LIVE_LOCAL | Sem consentimento automático ou execução de CLARIFY | E04 |
| WPS-REL-10 | Grounded Response Generation | Fatos admitidos e respostas tipadas | EXPERIMENTAL / LIVE_LOCAL | S03 vertical e exemplos NL delimitados; não qualificação global | E04,E05 |
| WPS-REL-11 | Answer Sufficiency | Evidência para obrigações da pergunta | EXPERIMENTAL / OFFLINE + LIVE_LOCAL S03 | Guard candidato específico G02; NL geral ainda UNQUALIFIED_EXPERIMENTAL | E05,E06 |
| WPS-REL-12 | Graph Context Extraction | Labels, chaves, IDs e padrões direcionais | EXPERIMENTAL / DOC + LIVE_LOCAL | Contexto derivado do índice admitido; dependências G02 conhecidas | E04,E06 |
| WPS-REL-13 | Local-first architecture | Engine local + Ollama local | USED / LIVE_LOCAL | Ensaio de rede desconectada em VM e pacote de jurado ainda NOT_RUN | E01,E02,E03 |

## 4. Camada visual (não são recursos nativos do Relate)

Inventário documental da interface WPF/MSAGL. A qualificação de cada marco deve ser consultada separadamente; não transferir PASS de harness visual para qualificação do banco ou do agente.

| ID | Capacidade | Implementação / limite | Evidência inicial |
|---|---|---|---|
| VIS-01 | Organic graph layout | MSAGL/WPF | E02,E07 |
| VIS-02 | Hierarchical graph layout | MSAGL/WPF; camadas não implicam causalidade | E02,E07 |
| VIS-03 | Radial graph layout | WPF; anéis por hops não direcionados | E02,E07 |
| VIS-04 | Progressive graph exploration | Expansão do grafo carregado; não consulta o engine a cada clique | E02,E07 |
| VIS-05 | Ghosted Frontier | Contexto visual tracejado | E02,E07 |
| VIS-06 | Structural Groups | Agrupamento visual de estrutura | E07 |
| VIS-07 | Conflict node highlighting | Contexto/observações opostas; não veredito | E03,E04,E07 |
| VIS-08 | Evidence highlighting | IDs retornados e ponteiros admitidos; distinguir ambos | E02,E03 |
| VIS-09 | Investigation Focus | Foco visual sem ampliar autoridade da consulta | E02 |
| VIS-10 | Floating graph toolbar | Zoom, fit, reset e expand/restore | E02,E07 |
| VIS-11 | Dynamic graph motion | Solver incremental e controles de movimento | E02,E07 |
| VIS-12 | Node & relationship inspection | Inspeção dos dados do snapshot | E02,E03 |
| VIS-13 | Graph canvas themes | Apresentação WPF | E07 |

## 5. Capacidades a investigar — backlog de descoberta

Os itens abaixo são candidatos iniciais; a leitura de cada guia oficial deverá confirmar nome, versão, semântica, interface suportada e limites. Não presumir disponibilidade no runtime 1.2.0 a partir de documentação rolling de outra versão.

| ID | Capacidade candidata | Uso atual | Interesse WPS | Prioridade proposta | Próxima verificação |
|---|---|---|---|---|---|
| FUT-01 | Vector search | NOT_IDENTIFIED | Seleção semântica de contexto/evidências | P1 | Guia oficial, versão, índice e métricas |
| FUT-02 | Full-text search | NOT_IDENTIFIED | Recuperação lexical de entidades e propriedades | P1 | Sintaxe, campos e comportamento |
| FUT-03 | Hybrid search | NOT_IDENTIFIED | Combinação lexical/vetorial | P1 | Ranking, limites e avaliação comparativa |
| FUT-04 | Vector embeddings | NOT_IDENTIFIED | Representações de contexto e consultas | P1 | Tipos, dimensões, custo e compatibilidade |
| FUT-05 | Graph-based agent memory | NOT_IDENTIFIED | Conhecimento reutilizável, proveniência e memória governada | P1 | Separar memória de evidência e consentimento |
| FUT-06 | Dynamic text-to-Cypher | NOT_USED em NL-001 | NL-002 supervisionado | P1 | Gramática, allowlist, autorização e limites; sem Cypher livre irrestrito |
| FUT-07 | Native .NET embedding | NOT_RUN | Integração futura WPF | P1 | Cliente suportado, licenças e equivalência de contratos |
| FUT-08 | Logical graph size limit | NOT_IDENTIFIED | Controle de crescimento lógico | P1 | Guia sizing; opções CLI/env e versão efetiva |
| FUT-09 | Memory sizing & capacity | NOT_RUN como benchmark | Preflight e dimensionamento | P1 | Medir grafo lógico, pico de abertura e RSS/working set |
| FUT-10 | Multi-process store access | NOT_RUN integralmente | Concorrência de componentes | P1 | Locks, leitores/escritores e lifecycle |
| FUT-11 | Crash & recovery | NOT_RUN como qualificação integral | Integridade e recuperação | P1 | Ensaios isolados de interrupção e reabertura |
| FUT-12 | Large graph scalability | NOT_RUN | Capacidade de investigação em escala | P1 | Benchmark separado, tamanhos/topologias controlados |
| FUT-13 | Native schema discovery | EXPERIMENTAL / LIVE_LOCAL (R1.8A) | Schema nativo e contexto estrutural portátil | P1 | E09,E10: 87/38/14 linhas; reconciliação offline; enriquecimento R1.8B NO_GO, não adotado |
| FUT-14 | Cypher parameter binding | NOT_IDENTIFIED | Parâmetros tipados em consultas autorizadas | P1 | O03,O13; verificar CLI --param e contrato de parâmetros em 1.2.0 |
| FUT-15 | Query plan diagnostics | NOT_IDENTIFIED | EXPLAIN, notificações e diagnóstico de planos | P1 | O03,O13; não usar EXPLAIN como barreira de segurança |
| FUT-16 | Safe mode | NOT_IDENTIFIED | Defesa em profundidade | P1 | O05; verificar --safe combinado com read-only; safe não equivale a read-only |
| FUT-17 | Ontology Graph Spec | PROPOSED | Semântica e restrições explícitas do dataset | P1 | O10; preview documentado; verificar versão, sintaxe e compatibilidade |
| FUT-18 | MCP server | NOT_IDENTIFIED | Alternativa de transporte governado | P1 | O14; testar ferramentas anunciadas em read-only e manter gateway WPS |
| FUT-19 | Agent skills | NOT_IDENTIFIED | Referências para agente desenvolvedor | P2 | O15; revisar conteúdo, versão e licença; não injetar tudo no Gemma |
| FUT-20 | Tool-call provenance graph | PROPOSED | Audit Graph separado do Evidence Graph | P2 | O11; derivar de recibos admitidos e preservar artefatos originais |
| FUT-21 | Agent trajectory timeline | PROPOSED | Trilha de operações observáveis | P2 | O12; registrar ordem, estados, tokens e falhas, não raciocínio interno |
| FUT-22 | Diffable graph memory | PROPOSED | Versionar snapshots sintéticos legíveis | P2 | O16; testar --snapshot-format json em store compatível; privacidade e equivalência lógica |
| FUT-23 | Native CLI telemetry | NOT_IDENTIFIED | Envelope, timings, columnTypes, notifications, planCache | P1 | O13; confrontar schema de saída e versão pinada |
| FUT-24 | Result truncation governance | EXPERIMENTAL / DOC + LIVE_LOCAL delimitado | Detectar cobertura parcial mesmo com exit 0 | P1 | E09,E10: extração nativa com cap 256; qualificação geral de row caps/envelope permanece NOT_RUN |
| FUT-25 | Graph integrity CI | PROPOSED | Gates determinísticos sem inferência | P2 | O17; pin, integridade, identidade, schema, proveniência, regressão e acesso |
| FUT-26 | Native clone / backup | NOT_IDENTIFIED | Cópias verificáveis para ensaios de recuperação | P2 | O05,O08; confirmar comportamento, versão e integridade |

### 5.1 Sizing and memory — primeira descoberta registrada

Referência oficial para aprofundamento: [Sizing and Memory](https://relatedb.ai/docs/guides/operate/sizing-and-memory/) (O01). Conforme análise anterior desse guia, a arquitetura mantém o grafo em memória e o tamanho do arquivo em disco não representa diretamente a RAM necessária. As estimativas por nó, propriedade e relacionamento variam com estrutura e versão; não devem virar limites fixos do WPS.

O limite lógico (`--logical-graph-size-limit` / `RELATE_LOGICAL_GRAPH_SIZE_LIMIT`, sujeitos à confirmação na versão efetivamente instalada) não deve ser tratado como teto rígido da memória total do processo ou garantia de que a abertura e as consultas caberão em RAM. Nenhum teste específico desse parâmetro foi realizado nesta revisão.

Candidatos de arquitetura (PROPOSED):

- `Graph Memory Budget Manager`: preflight de memória, dimensão lógica, pico de abertura, memória temporária de consulta e limites do host.
- `Context Budget Manager`: seleção de contexto, contagem efetiva de tokens, reserva de saída, prevenção de truncamento e comportamento seguro diante de excesso de contexto.
- `Resource Telemetry & Safety Gate`: coordenação de RAM/VRAM/CPU entre Relate, Ollama e WPF, limites explícitos e evidências de encerramento.

Estes componentes são independentes dos ajustes semânticos atuais e não estão autorizados para implementação pela matriz. Escalabilidade deve ser ensaiada separadamente da generalização LAB-005.

### 5.2 Síntese das novas descobertas documentais

Escopo: revisão de referências discutidas em 28/11/2026; nenhuma execução adicional, instalação, alteração de produção ou qualificação do runtime. As versões indicadas abaixo são as versões de verificação relatadas na leitura anterior dos guias, não garantias de disponibilidade em 1.2.0. A documentação rolling pode mudar. Relate 1.4.0 foi identificado na análise anterior como versão upstream mais recente; não é uma autorização de upgrade. Manter 1.2.0 nos ensaios congelados.

| Tema | Descoberta / aplicação candidata | Limite |
|---|---|---|
| Text to Cypher (O03; 1.2.0) | Descoberta nativa de schema, padrões source/type/target, parâmetros e EXPLAIN; complementar WPS-REL-12 e NL-002 | Schema estrutural não prova semântica nem generalização; não liberar Cypher arbitrário |
| Agent memory (O04; 1.3.0) | Entity/Episode/Fact, proveniência, valid time e record time, histórico de correções | Memória do agente separada de evidência admitida; fatos produzidos pelo modelo não são verdade independente |
| Agent safety (O05; 1.0.1) | read-only, safe mode, limites, clone; reconciliar controles nativos com os do host | Safe mode não garante ausência de escrita; consentimento e validação continuam obrigatórios |
| Hybrid search (O06) | Full-text/BM25, vetores, fusão de rankings e traversal para seleção de contexto; RRF em Cypher e sintaxe COMBINE/WRRF preview a investigar | Ranking não autentica identidade; avaliar cobertura e custo; não presumir suporte da versão pinada |
| Shared stores (O07; 1.3.0) | Snapshot read-only, live follow em directory stores e serving process | Locks e concorrência dependem do formato; não presumir acesso concorrente a .rl com escritor |
| Crash recovery (O08; 1.1.0) | Snapshot/WAL, reabertura e recuperação controlada | Recuperação do banco não recupera automaticamente consentimento, recibos e estado WPS |
| .NET embedding (O09; cliente introduzido em 1.2.0, guia mais recente 1.4.0) | Relate.Net e librelate_ffi como alternativa à CLI | Preservar isolamento e governança da bridge; benchmark separado, não migração atual |
| Ontology (O10; 1.3.0, preview) | Ontology Graph Spec 1.1.0, YAML/JSON, semântica de labels/relações e restrições | Verificar formato real; nenhuma ontologia WPS qualificada |
| Tool-call provenance (O11) | Relacionar Run/Plan ID, chamadas, templates, hashes, snapshot, recibos, decisões e encerramento | Grafo de auditoria derivado, não substitui recibos nem constitui cadeia de custódia completa |
| Agent trajectory (O12) | Timeline das operações, ferramentas, estados, tempos e tokens | Trilha observável, não exposição de raciocínio interno |
| Agent CLI (O13; 1.3.0) | agent-context, envelope, parâmetros, limites, timeout e telemetria | Reconciliar opções e comportamento com 1.2.0; saída parcial pode ter exit 0 |
| MCP (O14; 1.2.0) | get_schema e read_cypher em read-only; write_cypher indisponível segundo guia | Testar discovery e permissões reais; não expor Cypher livre ao LLM |
| Agent skills (O15) | Skill geral e especializações em memória, GraphRAG, schema, tuning e migração vetorial | Referência para desenvolvedor; não ampliar contexto ou autoridade do investigador |
| Diffable memory (O16; 1.3.0) | Checkpoint JSON e revisão Git de grafos sintéticos | Git diff não substitui hashes; não publicar grafos reais |
| CI (O17; 1.4.0) | Binário pinado, assinatura, read-only e gates de consultas | Não promover gates existentes; verificar cada ensaio e dependência |

### 5.3 Governança de cobertura e recursos — proposta

Separar três falhas possíveis: (1) resultado Relate limitado/truncado, inclusive sucesso técnico com cobertura parcial; (2) saturação/truncamento do contexto LLM; (3) evidências recuperadas ou selecionadas insuficientes para a pergunta. Registrar contagens retornadas e totais quando conhecidas, limites efetivos e estado de cobertura; UNKNOWN quando indisponível. Não inferir ausência global, completude ou suficiência de exit code 0. Avaliar campos truncated/rowCap e limites documentados, incluindo o cap de 100 linhas relatado em condições de agente, somente em testes isolados compatíveis com a versão.

### 5.4 Audit Graph e DFIR — proposta

Relacionar futuramente Evidence Graph (persistências, arquivos, PE, YARA, MACB), Investigation Audit Graph (consultas, ferramentas, autorizações, recibos e evidências utilizadas) e registros de custódia. Manter snapshots investigados read-only, grafo operacional separado, fontes autoritativas e distinção observado/derivado/desconhecido. Referência: [Issue #45, contribuição DFIR](https://github.com/Lukskywalkerman/WinPersistScope/issues/45#issuecomment-7234454999). Não constitui cadeia de custódia qualificada. Gates de integridade de grafo propostos para CI: identidade, referência, schema, proveniência, snapshot, regressão e segurança; nomes/contratos ainda não aprovados.

### 5.5 Native schema discovery — evidência experimental 28/11/2026

Fonte principal: E09 (arquivo de rodadas arquivado no commit ce421d5), código de extração/validação E10 e runner sequencial E11. As observações LIVE abaixo são resultados registrados pelo mantenedor; capturas e logs brutos permanecem locais, não reexecutados nesta revisão.

- R1.8A: Relate 1.2.0 em Windows, três consultas fixas read-only, cap 256, sem modelo. nodeTypeProperties 87 linhas; relTypeProperties 38; padrões direcionais 14. Extração OK; admissão original BLOCKED_NATIVE_COMPATIBILITY/NATIVE_NULLABILITY_CONFLICT preservada.
- R1.8A.1: separar presença de propriedade, tipo e nulabilidade do valor presente; validar mandatory quando retornado. A projeção SQL/Cypher efetiva das duas consultas não seleciona mandatory; portanto sua ausência na captura não prova indisponibilidade da procedure na versão 1.2.0. Constraints formais UNKNOWN. Reconciliação offline das 139 linhas com índice admitido; 14/14 regressões focadas PASS relatadas pelo mantenedor; zero novas consultas ou inferências. Correção genérica experimental.
- R1.8A.2: associações por conjunto de labels e tipo de relação, sem novas instâncias de resposta. TOKEN_BUDGET_UNKNOWN inicial; proposta de compactação não adotada. Recibos e hashes preservados.
- R1.8A.3: probe isolado, 5856 tokens de entrada, 8192 alocados, reserva 1000 e margem 1336; não é resultado pontuado de B.
- R1.8B: dez novas chamadas sequenciais tecnicamente seguras; 5765–5856 tokens de entrada, margem 1336–1427 após reservar 1000, zero falhas técnicas. Final 7/10→6/10; status bruto 5/10→4/10; direção 5/8→4/8; tipo de resposta 5/10→4/10; operação e sujeito 8/8; ambiguidades protegidas pelo host 2/2. SEM16-01 regrediu; nenhuma recuperação. NO_GO para enriquecimento, R1.8C NOT_AUTHORIZED. Não atribuir o erro semântico ao engine nem inferir efeito causal da quantidade de tokens.
- Tempo B 90,58 s; model wall 70,79 s; p50 7,95 s, p95 16,27 s (nearest-rank, n=10). Extração nativa histórica 0,765 s; admissão offline histórica UNKNOWN. Não confundir custo de extração com inferência.
- FUT-13 passa de candidato documental para uso experimental em laboratório, não recurso de produção. Nenhuma mudança de contagem de IDs: 15 REL, 13 WPS-REL, 13 VIS e 26 FUT continuam sendo categorias do inventário, não categorias mutuamente exclusivas de adoção. R1.4 continua referência; generalização e LEVEL 2 NOT_RUN.

### 5.6 Reconciliação parcial com código arquivado (ce421d5)

- WPS-REL-02: biblioteca determinística de templates versionada, hash e allowlist, binding de subjectId; backend SUPERVISED_CLI_FULL_INDEX. FUT-14 não promovido: binding do host não equivale a parâmetro Cypher nativo.
- FUT-06/14/15: native_query_safety.py possui inspeção de readiness com execução nativa desabilitada, lifecycle/readOnly/parameters/explain/queryType NOT_RUN; não declarar integração Python nativa.
- WPS-REL-11: answerability.py implementa contrato 0.2.0 e separa intenção, capacidade, alinhamento e classificação não suportada. Não equivale à qualificação LEVEL 2.
- VIS-06/12 e WPS-REL-12: DerivedViewContext 0.2.1 separa dados registrados, estrutura derivada, estado visual e categorias Collection Sources. Categoria não é pertença persistida; sem herança de vizinhos, total global não afirmado. 36/36 checks C# derivados PASS relatados no arquivo de rodadas; não implica qualificação LIVE geral.
- WPS-REL-09/FUT-23: telemetria assinada de worker distingue tentativa, recibo ausente e lifecycle; não atribuir crédito de modelo ao host. Não confundir telemetria do WPS com envelope/timings nativos do Relate, ainda a reconciliar.
- Arquivamento relatado: 14 suítes Python offline PASS, WPF Release sem erros/avisos, 36/36 C# derived-view checks, 57 hashes R3 e 10 arquivos de freeze candidato verificados. Não somar suítes sobrepostas nem inferir reexecução LIVE.

### 5.7 Graph Analytics & contextual exposure — referência comunitária (SPEC_ONLY)

Fonte externa C01: Alexandre Lotti, [The Graph Intelligence Journey — Cybersecurity Edition, Artigo 1: O invasor não vê tabelas. Ele explora conexões](https://medium.com/@lotti.alexandre/the-graph-intelligence-journey-cybersecurity-edition-137ce5208379), texto integral revisado em 2026-11-28, e [publicação LinkedIn](https://www.linkedin.com/posts/alexandre-lotti-9ab619ab_neo4j-graphintelligence-cybersecurity-share-7532415058673287169-hhNK/). Referência conceitual externa, não teste de Relate, resultado empírico, colaboração estabelecida ou endosso ao WPS.

O artigo propõe integrar inventários/CMDB, identidade, vulnerabilidades, firewall e monitoramento por normalização com proveniência, grafo Neo4j e investigação Cypher/GDS. Examina caminhos potenciais de exposição e movimentação lateral, criticidade contextual e dependências. Conectividade não comprova explorabilidade; centralidade não comprova vulnerabilidade; comunidades não comprovam grupos maliciosos. Permissões, controles, segmentação, condições técnicas e temporalidade são necessários para interpretar exposição. A PoC sugerida começa pela pergunta de negócio e compara esforço, tempo, cobertura, relevância e viabilidade com o processo vigente. Não apresenta resultados medidos de uma implementação.

Complementaridade proposta pelo WPS: investigação local de evidências do endpoint versus contexto de infraestrutura distribuída. Não inferir caminhos de ataque a partir apenas de persistência ou proximidade estrutural; integração entre escalas depende de fontes autorizadas, identidade, proveniência, cobertura e contratos futuros.

| ID de pesquisa WPS | Proposta | Critério preliminar de qualificação |
|---|---|---|
| GA-01 | Betweenness Centrality | Definir projeção, direção, pesos, normalização e oráculos sintéticos; relevância intermediária não é ameaça |
| GA-02 | PageRank | Definir semântica das arestas, direção, damping, convergência e casos de referência; ranking estrutural não é risco |
| GA-03 | Community Detection | Comparar métodos, estabilidade/seed quando aplicável, resolução e oráculos; não confundir com Structural Groups existentes |
| GA-04 | Evidence Path Analysis | Caminhos tipados, limitados, vinculados a registros e proveniência; distinguir existência de caminho de viabilidade de ataque |
| GA-05 | Temporal Graph Analysis | Timestamps, validade/observação, incerteza e lacunas; não inferir causalidade por sequência temporal |
| GA-06 | Contextual Exposure Analysis | Contratos de condições/permissões/controles/criticidade; exposição potencial não é exploração confirmada |
| GA-07 | Human Investigation Efficiency Benchmark | Comparar inspeção JSON, grafo interativo e grafo+Agent SMITH em tarefas controladas |

GA-01–07 são propostas próprias derivadas da leitura, não capacidades nativas verificadas do Relate. GDS citado pelo autor pertence ao ecossistema Neo4j; disponibilidade/equivalência em Relate 1.2.0 UNKNOWN. Avaliar backend analítico local independente se necessário, com identidade de snapshot, parâmetros, versões, limites, resultados reproduzíveis e distinção entre dados observados e métricas derivadas. Nenhum algoritmo novo implementado ou executado. Graph Analytics Mode, explicação governada de resultados determinísticos e overlays são conceitos de UX futuros.

GA-07: medir tempo até evidência, correção de conclusões sustentadas, cobertura, conclusões indevidas, esforço humano, reprodutibilidade e eficácia da revisão humana. Definir tarefas, oráculos, participantes/revisores reais, contrabalanceamento e critérios antes de testar; não pressupor múltiplos revisores disponíveis, nem confundir eficácia humana com acurácia do planner. Fonte C01 inspira a metodologia; os três braços e métricas específicas são propostas WPS.

Vínculo: [Issue #45](https://github.com/Lukskywalkerman/WinPersistScope/issues/45). Sete itens GA constituem backlog analítico separado; os 67 IDs REL/WPS-REL/VIS/FUT permanecem inalterados. Nenhuma promoção, mudança de prioridade do hackathon, alteração de R1.4, acesso ao prospectivo ou autorização de execução.

### 5.8 Graph-centric software architecture — visão de produto (SPEC_ONLY)

Discussão do mantenedor em 28–29/11/2026, após leitura de Alexandre Lotti (C01) e referências de cybersecurity compartilhadas por Eliézer. Distinguir grafo como ferramenta analítica pontual de grafo como fundação transversal do software. GCSA (Graph-Centric Software Architecture) e GII (Graph-Integrated Intelligence) são rótulos conceituais propostos, não reivindicações de novidade científica ou marcas. O Evidence Graph deve conectar scanner, inspeção PE/arquivos, logs, identidades, inteligência de ameaças, análise temporal, analytics, Agent SMITH e auditoria. Cada módulo poderá enriquecer outros por meio de identidades e evidências compartilhadas; benefício cumulativo é hipótese, dependente de qualidade, cobertura, proveniência, resolução de identidade e governança. Não presumir que todos esses módulos existam hoje. O grafo é tecido conjuntivo, não apenas visualização. Preservar dados originais, distinguir observação, derivação e hipótese; acessos e escritas de cada módulo por contratos explícitos.

Posicionamento a investigar: Windows desktop open source, local-first, banco relacional em grafo integrado via CLI supervisionada, ferramentas investigativas e LLM local. Não confundir com embedding .NET in-process. Microsoft Sentinel Graph e Wiz Security Graph são exemplos de abordagens integradas existentes, com foco empresarial/cloud; nenhuma análise competitiva exaustiva ou alegação de pioneirismo. Convergência conceitual com Alexandria/E.M.I.L.I.A., Scientific Integrity Engine, Audit Contract e meta-learning do OpenCanvas Pro não implica integração técnica, dependência ou fusão dos projetos.

### 5.9 Cybersecurity Knowledge Layer — CKL-01–08 (SPEC_ONLY / NOT_RUN)

Referências de estudo compartilhadas por Eliézer (28/11):
- C02: [Neo4j — Graphs for Cybersecurity](https://neo4j.com/whitepapers/graphs-for-cybersecurity/), whitepaper sobre modelagem de infraestrutura, políticas, dependências e digital twins.
- C03: [Neo4j — Agentic AI in Cybersecurity](https://neo4j.com/blog/security/agentic-ai-in-cybersecurity/), Pedro Leitão; CKL com ontologia, dados operacionais/grounding e memória contextual.
- C04: [Neo4j — Cybersecurity use cases](https://neo4j.com/developer/industry-use-cases/cybersecurity/), referência de análise de exposição, vulnerabilidades e supply chain; endereço original compartilhado https://neo4j.com/industry-use-cases/cybersecurity/.
- C05: [neo4j-graph-examples/cybersecurity](https://github.com/neo4j-graph-examples/cybersecurity), referência candidata; auditar código, licença e compatibilidade com Relate antes de qualquer reutilização.

Síntese da discussão: agentes especializados podem compartilhar uma camada de conhecimento formada por ontologia, evidências operacionais e memória contextual, mediada por políticas/contratos. A aceleração de ameaças assistidas por IA motiva investigação defensiva mais eficiente, mas não prova capacidade do WPS de detectar ou prevenir tais ataques. Referências de fabricantes não são validação independente. Reconfirmar conteúdo e disponibilidade das fontes antes da publicação; não inferir compatibilidade Neo4j/Relate.

| ID | Pesquisa futura | Objetivo / limite |
|---|---|---|
| CKL-01 | Security Ontology | Tipos, relações, regras, identidade e semântica de segurança; distinguir schema de fatos registrados |
| CKL-02 | Contextual Security Memory | Revisões humanas versionadas, identidade verificável, validade temporal, revogação e comparação entre auditorias; decisão anterior não implica confiança permanente |
| CKL-03 | Temporal Evidence Graph | Relacionar snapshots, mudanças e intervalos observados; ausência de evidência não prova ausência do evento |
| CKL-04 | Windows Endpoint Digital Twin | Evolução Evidence Graph → Temporal Evidence Graph → representação contextual atualizada do endpoint; cobertura, atualização e precisão ainda a qualificar |
| CKL-05 | Software Supply Chain Graph / SBOM | Mapear componentes, versões e dependências (SPDX/CycloneDX), PE e software instalado; também governança de dependências do próprio WPS |
| CKL-06 | Contextual Vulnerability Prioritization | Relacionar CVEs, versões, exposição e controles; associação não prova aplicabilidade, exploração ou comprometimento |
| CKL-07 | Shared Knowledge for Specialized Agents | Threat hunting, DFIR e auditoria com acesso governado a conhecimento compartilhado; MCP candidato, não requisito imediato |
| CKL-08 | Knowledge Provenance & Memory Governance | Evidência, autoria, temporalidade, confiança, proteção contra poisoning, revisão e revogação; não promover conclusões do LLM a fatos automaticamente |

Exemplo futuro: tarefa agendada investigada em auditoria anterior; recuperar decisão humana e comparar hash, assinatura, localização, configuração, identidade e contexto atuais. Alteração ou lacuna exige nova revisão, não confiança herdada. Módulos de processos, rede, logs, arquivos/PE, Registro, identidades e software podem ampliar cobertura em etapas; não declarar digital twin completo. Relacionar GA-01–07, FUT-05/13/17/18/20/21/22, Expert Mode e DFIR; evitar duplicar implementações de memória, identidade e proveniência.

### 5.10 Unicode & Identity Inspector — UNI-01–08 (SPEC_ONLY / NOT_RUN)

Origem: demonstração de homografia IDN vista pelo mantenedor em 29/11/2026. A prioridade é inspeção determinística local de identidade Unicode em todo WPS; verificação de domínios/reputação é extensão opcional. Aplicável a nomes de executáveis, arquivos, processos, serviços, tarefas, entradas do Registro, caminhos e domínios. Não reduzir detecção a alfabeto cirílico. Unicode legítimo, scripts mistos e nomes visualmente similares não são por si só sinais de malware.

Referências: [Unicode UTS #39 — Unicode Security Mechanisms](https://unicode.org/reports/tr39/), [Microsoft — Security Considerations: International Features](https://learn.microsoft.com/en-us/windows/win32/intl/security-considerations--international-features), [VirusTotal URL analysis](https://www.virustotal.com/gui/home/url). Fixar versões de Unicode, tabelas confusables e regras; verificar licença e atualização antes de implementação. UTS #39 skeleton é representação analítica de semelhança, não canonicalização de identidade do Windows nem prova de intenção.

| ID | Pesquisa futura | Objetivo / limite |
|---|---|---|
| UNI-01 | Unicode Character Inspector | Mostrar code points, nomes, scripts e diferenças entre strings; preservar original e exibir controles de forma segura |
| UNI-02 | Confusable Skeleton Engine | Comparação por skeleton UTS #39, dados versionados; analisar colisões sem fundir entidades |
| UNI-03 | Invisible & Bidirectional Character Detection | Identificar controles bidi, invisíveis e diferenças de apresentação; reportar contexto e não bloquear idiomas legítimos |
| UNI-04 | Windows Identity Comparison | Comparar nomes, caminhos e referências com regras próprias de identidade Windows; distinguir igualdade ordinal, normalização, case e semelhança visual |
| UNI-05 | Evidence Graph Integration | Relacionar observações por CONFUSABLE_WITH, versão/regra, code points, hash/assinatura/proveniência; não inferir SAME_AS nem malware |
| UNI-06 | IDN & Domain Inspector | Análise local de hostname, Unicode/Punycode, scripts e semelhança; não navegar automaticamente para destino suspeito |
| UNI-07 | Optional External Reputation Lookup | VirusTotal opcional, opt-in explícito, minimização de dados, sem URLs privadas/tokens/arquivos enviados automaticamente; zero detecções não prova segurança |
| UNI-08 | Unicode Security Benchmark | Fixtures sintéticas de confusables, scripts legítimos, controles, normalização, pares não equivalentes e casos adversariais; medir falsos positivos/negativos, cobertura, tempo e preservação de evidência |

Arquitetura: strings originais e identidade coletada são imutáveis; skeleton, normalização, scripts e alertas são campos derivados, versionados. Comparações dependem do contexto e conjunto de referências confiáveis. Usar índices/grupos de skeleton quando apropriado, evitando comparação quadrática indiscriminada; avaliar custo, sem promessa de desempenho. Interface Expert Mode: referência versus observado, caracteres divergentes, status de igualdade exata e semelhança, hash/assinatura/localização e link para grafo; resultado de malware indeterminado sem evidência adicional. Exemplo sintético: example.exe versus exаmple.exe (U+0061 versus U+0430); nenhuma URL ativa ou navegação necessária.

Agent SMITH poderá consultar relações de semelhança já registradas, persistência associada, diferenças de assinatura/hash/localização e mudanças entre auditorias, sem veredicto automático. Integrar com CKL-02/03/08, Expert Mode e GA; usar motor determinístico sem LLM nem rede na análise principal.

**Escopo:** todos os 16 novos IDs CKL/UNI são backlog pós-hackathon da Desktop Edition, complementares aos 67 IDs principais e GA-01–07, sem duplicar capacidades nativas Relate. Nenhuma implementação, teste, benchmark, integração externa ou alteração de critérios SUB/PUB autorizada por esta anotação.

### 5.11 Hermes Agent e memória relacional governada — referência de P&D (SPEC_ONLY / NOT_RUN)

Discussão de 29–30/11/2026. [Hermes Agent (Nous Research)](https://github.com/NousResearch/hermes-agent) é referência candidata de orquestração, memória persistente, recuperação de sessões, skills reutilizáveis e aprendizado procedural externo aos pesos do LLM. Documentação: [Memory](https://hermes-agent.nousresearch.com/docs/user-guide/features/memory), [Skills](https://hermes-agent.nousresearch.com/docs/user-guide/features/skills), [Architecture](https://hermes-agent.nousresearch.com/docs/developer-guide/architecture). Estudo futuro: agent loop, tool dispatch, prompt assembly, session storage, limites de contexto, provedores externos de memória e ciclo de criação/revisão de skills. Não houve auditoria integral do código, execução, instalação ou verificação de compatibilidade/licenças nesta anotação; reconfirmar versão, paths e licença antes de reutilizar. Não presumir conector Hermes–Relate existente.

Relate é candidato a substrato de persistência e recuperação relacional, não substituto automático da orquestração do agente. Referências documentais a rever na versão pinada:
- [Give an agent a memory](https://relatedb.ai/docs/get-started/agent-memory/)
- [Model agent memory](https://relatedb.ai/docs/guides/agents/model-agent-memory/)
- [Diffable memory](https://relatedb.ai/docs/guides/agents/diffable-memory/)
- [Tool-call provenance](https://relatedb.ai/cookbook/tool-call-provenance/)
- [Agent skill](https://relatedb.ai/docs/guides/agents/install-the-skill/)

Hipótese arquitetural WPS: Planner/Executor/Narrator + governança do host + núcleo de conhecimento Relate. Memória episódica (execuções e observações), semântica (entidades/fatos), procedural (procedimentos) e temporal (validade e registro de mudanças) relacionadas a evidências, versões, ferramentas, resultados, falhas, precondições e limites. Comparar persistência textual/SQLite/FTS com recuperação relacional e híbrida em futuros estudos; não afirmar vantagem sem benchmark. LLM substituível, memória externa não equivale a retreino. Skills aprendidas são candidatas, exigem revisão, validação, versionamento, escopo e revogação antes de execução autorizada; não podem alterar políticas ou promover conclusões a fatos. Preservar histórico, separar tempo de validade e observação, não usar coincidência de caminho como identidade do arquivo. Retenção, dimensionamento RAM/disco, recuperação seletiva, orçamento de contexto e resistência a poisoning são requisitos de estudo.

Vincular a CKL-02/07/08, FUT-05/19/20/21/22 e futuros estudos de orçamento de memória/contexto; não criar IDs duplicados. Aplicabilidade conceitual também à E.M.I.L.I.A./Alexandria, sem integração ou dependência entre projetos. Pós-hackathon apenas; nenhuma alteração do RC1, Agent SMITH operacional, dependências ou escopo de entrega.

## 6. Checkpoint experimental — 27/11/2026

| Indicador | Resultado documentado |
|---|---|
| Relate 1.2.0 | Adotado como principal na integração; 1.0.1 histórico preservado |
| Jornada WPF vertical com 1.2.0 | 68/68 checks PASS_LOCAL_VERTICAL; revisão manual local relatada |
| Comparação lógica 1.0.1 × 1.2.0 | PASS no escopo de importação, templates e renderer documentado |
| NL-EVAL-001 R1.4 | 31/32 decisões finais corretas (96,875%), 32/32 conclusão técnica |
| Inferência R1.4 | 21 chamadas Gemma; 11 caminhos sem modelo; zero falhas técnicas |
| Contexto efetivo R1.4 | 8192; nenhum truncamento/saturação observado no trecho de logs |
| Limitação semântica | NEIGHBORS-01: CLARIFY indevido preservado |
| Tempo R1.4 | 106,093 s; p50 4,365 s; p95 4,711 s |
| Generalização / LAB-005 | NOT_RUN |
| NL LEVEL 2 / groundedness / sufficiency da matriz R1.4 | NOT_RUN |
| Produção / distribuição / VM limpa | Não qualificada integralmente; sem promoção |

A taxa R1.4 é do pipeline de planejamento, não acurácia exclusiva do Gemma e não representa execução de consultas Relate. Há correção do host em AMBIGUOUS-01. Resultados LIVE anteriores (S03 e exemplos NL) pertencem a ensaios diferentes, com escopos específicos. E01,E04,E05,E08.

### 6.1 Checkpoint posterior — 28/11/2026

Arquivo de rodadas E09 confirma R1.7A NO_GO e R1.8B NO_GO; R1.4 permanece referência experimental, não baseline promovida. Os bancos DEV e PROSPECTIVE v0.2 (32 casos cada) estão PREPARED_NOT_FROZEN no registro de preparação (E12); revisão formal e autorização independentes ainda necessárias. Reconciliação v0.2 LEVEL 0: 127 checks PASS, 30/32 decisões de fixtures, zero Gemma/Relate; não é comparação de acurácia com R1.4 LIVE. Prospectivo não executado/tunado; não consultar perguntas para ajustes. Recibos históricos vinculados a fontes anteriores podem recusar o checkout atual. Não reescrever hashes para passar. Arquivo de rodadas não é pacote portátil de reprodução.

### 6.2 Pausa científica e prioridade de produto — 28/11/2026

O mantenedor decidiu pausar a qualificação formal após RC1.0C, priorizando a demonstração funcional do hackathon a partir de 30/11. Ver [Master Plan v0.4.0](https://github.com/Lukskywalkerman/WinPersistScope/blob/66a4fc36634b73451d6574e760af6cecda4802f2/docs/relate-edition/HACKATHON-SUBMISSION-MASTER-PLAN.md) e [checkpoint Agent SMITH](https://github.com/Lukskywalkerman/WinPersistScope/blob/9cd20070ae47c275ae0c7b753079971c868a5bc4/docs/relate-edition/AGENT-SMITH-NL-001.md).

F0/F0.1: identidade histórica incompleta, freeze R1.4 NO_GO, RC1 reconstruído não herda 31/32. RC1.0: 19 testes offline PASS; admissão de metadados v1.0.1: 10/10 estágios relatados, contexto/backend de inferência NOT_OBSERVED e ambiente servidor UNKNOWN; revisão pendente. [RC1.0C](https://github.com/Lukskywalkerman/WinPersistScope/blob/13aae4fe606804d3ff09dc72d63a4b3049a786e9/docs/relate-edition/nl-eval-001/RC1.0C-METRIC-SCHEMA-PROPOSAL-v0.1/REPORT.md): 32 casos auditados, oito adjudicações pendentes, 23 testes sintéticos PASS; legacy/adjudicated scoring proposto, sem integração/rescore. RC1 DEV permanece NO_GO/NOT_RUN. Nenhum freeze ou promoção. LAB-005, prospectivo e LEVEL 2 permanecem separados e NOT_RUN.

Prioridades do produto (EXPERIMENTAL / ainda a implementar/validar): NLP visual e ação do grafo, perguntas guiadas sem Ollama, respostas com evidência e execução automática read-only apenas dentro de escopo autorizado explicitamente. Preservar modo manual, allowlist, validação do host, limites, CLARIFY/recusa, auditoria, proveniência e cancelamento. Não autorizar Cypher arbitrário, escrita, shell ou remediação. Separar código/artefatos exploratórios dos experimentos selados.

Segundo dataset demonstrativo sintético DEMO-B (nome provisório): meta sugerida 200–300 nós/300–600 relações, 20–30 perguntas com expectativas registradas antes da execução. Topologia, entidades, fontes, conflitos e lacunas distintos. G02 atualmente pinado e índices com limites <64 nós/arestas: implementar admissão genérica e seleção delimitada de contexto antes de alegar suporte; não apenas elevar caps. FUT-08/09/12/13/23/24 e WPS-REL governança/extração permanecem relevantes. Dimensões e testes são propostas, não resultados. Relatar métricas exploratórias reais, sem alegação de generalização independente. Não reutilizar LAB-005 nem banco prospectivo para ajuste. Manter os 67 IDs do inventário principal e GA-01–07 inalterados.

Retomada científica após hackathon na Desktop Edition: adjudicação, selagem da política de métricas, integração do avaliador separadamente autorizada, rescore offline, nova admissão, DEV, freeze, prospectivo, LAB-005 e LEVEL 2. Consolidar Runtime Identity & Dependency Manifest, Dataset Admission Contract, Context Budget Manager e Graph Memory Budget Manager como propostas de arquitetura; automatizar verificações e autorizações por escopo, relatórios por exceção e reutilização de evidência válida.

## 7. Registro de estudo da documentação oficial

| ID | Guia / tema | Situação | Próximo passo |
|---|---|---|---|
| DOC-01 | Sizing and Memory | Análise documental inicial registrada (O01) | Reconciliar FUT-08/09/12 |
| DOC-02 | Text to Cypher | Análise documental inicial registrada (O03) | Reconciliar FUT-06/13/14/15 |
| DOC-03 | Model Agent Memory | Análise documental inicial registrada (O04) | Reconciliar FUT-05 |
| DOC-04 | Keep an Agent Safe | Análise documental inicial registrada (O05) | Reconciliar FUT-16/26 |
| DOC-05 | Full-text and Hybrid Search | Análise documental inicial registrada (O06) | Reconciliar FUT-01/02/03/04 |
| DOC-06 | Two Processes, One Store | Análise documental inicial registrada (O07) | Reconciliar FUT-10 |
| DOC-07 | Crash and Recovery | Análise documental inicial registrada (O08) | Reconciliar FUT-11 |
| DOC-08 | .NET Embedding | Análise documental inicial registrada (O09) | Reconciliar FUT-07 |
| DOC-09 | Ontology Graph Spec | Análise documental inicial registrada (O10) | Reconciliar FUT-17 |
| DOC-10 | Tool-call Provenance | Análise documental inicial registrada (O11) | Reconciliar FUT-20 |
| DOC-11 | Agent Trajectory Timeline | Análise documental inicial registrada (O12) | Reconciliar FUT-21 |
| DOC-12 | Drive Relate from an Agent | Análise documental inicial registrada (O13) | Reconciliar FUT-14/23/24 |
| DOC-13 | Connect over MCP | Análise documental inicial registrada (O14) | Reconciliar FUT-18 |
| DOC-14 | Agent Skills | Análise documental inicial registrada (O15) | Reconciliar FUT-19 |
| DOC-15 | Diffable Memory | Análise documental inicial registrada (O16) | Reconciliar FUT-22 |
| DOC-16 | Use Relate in CI | Análise documental inicial registrada (O17) | Reconciliar FUT-25 |
| DOC-17 | Capability / samples catalogs and docs index | Análise documental inicial registrada (O18/O19/O20) | Reconciliar Inventário sistemático; não auditado integralmente |

Índice de referência: https://relatedb.ai/docs/. 8/8 guias iniciais estudados documentalmente em conversa; guias adicionais e catálogos registrados, não executados nem integralmente auditados.

Referência externa complementar, não evidência de capacidade WPS: [NorthWindPLUS / Neo4jRelate — Marcos Pinedo](https://github.com/Flyer-Boy/NewApproach/tree/main/NorthWindPLUS/Neo4jRelate). Estudar seleção de contexto, biblioteca de consultas, memória e ferramentas governadas; verificar licenças antes de qualquer reutilização de código.

### 7.1 Relate ecosystem & reference implementations

Inventário inicial da organização [relatedb](https://github.com/orgs/relatedb/repositories). Referências de pesquisa, não dependências do WPS; verificar fork/upstream, licença, versão e adaptações específicas antes de reutilizar código.

| ID | Repositório | Interesse / limitação |
|---|---|---|
| ECO-01 | [relate](https://github.com/relatedb/relate) | Motor principal; versões e release |
| ECO-02 | [relate-web](https://github.com/relatedb/relate-web) | Cookbook, WASM, docs graph e verificação executável de exemplos; README consultado |
| ECO-03 | [graphiti](https://github.com/relatedb/graphiti) | Memória temporal, episódios, proveniência e recuperação híbrida; README consultado; integração específica Relate não verificada |
| ECO-04 | [relate-mistral](https://github.com/relatedb/relate-mistral) | MCP/Skills para Mistral Vibe; README consultado; não instalar nem conceder write_cypher ao investigador |
| ECO-05 | [cognee-community](https://github.com/relatedb/cognee-community) | Adaptadores e pipelines de memória; README consultado; verificar adapter Relate efetivo |
| ECO-06 | [relate-gram](https://github.com/relatedb/relate-gram) | Import/export textual, identidade e determinismo; README consultado; Windows não testado segundo README |
| ECO-07 | [vortex](https://github.com/relatedb/vortex) | Formato colunar e processamento; README consultado; papel específico no Relate a verificar |
| ECO-08 | [relate-contrib](https://github.com/relatedb/relate-contrib) | README não recuperado; finalidade UNKNOWN |
| ECO-09 | [scoop-bucket](https://github.com/relatedb/scoop-bucket) | Distribuição Windows; inventário de nome, sem revisão de instalação |
| ECO-10 | [homebrew-tap](https://github.com/relatedb/homebrew-tap) | Distribuição Homebrew; inventário de nome |
| ECO-11 | [NorthWindPLUS / Neo4jRelate](https://github.com/Flyer-Boy/NewApproach/tree/main/NorthWindPLUS/Neo4jRelate) | Referência externa independente: biblioteca de consultas, contexto, memória e governança; sem adoção de código |

Prioridade documental proposta: relate-web, relate-mistral, graphiti, cognee-community e relate-gram. Não confundir repositórios hospedados pela organização com projetos originalmente desenvolvidos por ela ou integrações qualificadas.

### 7.2 GraphAcademy — Get Started with Relate (28/11/2026)

Referência educacional oficial: [Get Started with Relate](https://graphacademy.neo4j.com/courses/relate-get-started); [aula 1.6 — Write and Read With an Agent](https://graphacademy.neo4j.com/courses/relate-get-started/1-install-load-and-query/6-write-and-read-with-an-agent). Curso concluído pelo mantenedor em 28/11/2026, conforme certificado apresentado. Texto integral da aula 1.6 fornecido pelo mantenedor: Agent Skill/agent-context, envelope JSON (columns/rows/truncated), cap de impressão (100 no contexto descrito), read-only, parâmetros e exit codes 0/5/6. Referência documental para FUT-14/19/23/24; não prova compatibilidade integral com a versão 1.2.0 pinada.

Exercícios locais Windows, resultados relatados pelo mantenedor: desafio 1.2 concluído; desafio 1.5 importação de três pessoas e seis linhas CSV, quatro WORKS_ON e três pessoas ligadas a relate. MERGE elimina duplicação da relação e MATCH sem pessoa correspondente não gera relação. Pipeline Get-Content -Raw | relate query rejeitado com U+FEFF; alterar OutputEncoding para UTF-8 sem BOM não resolveu; redirecionamento CMD funcionou. CSV com file:/// e diretório relativo indisponível; nome relativo do arquivo e diretório autorizado absoluto funcionaram. Duas variáveis de caminho foram alteradas juntas; causa isolada não estabelecida. Versão exata executada no exercício não registrada neste checkpoint. Evidências de aprendizagem/interop relatadas, não qualificação WPS ou benchmark.

Proposta LAB-006 (post-hackathon, SPEC_ONLY): CLI-01 skill/integridade, CLI-02 agent-context/versão, CLI-03 envelope, CLI-04 truncamento, CLI-05 parâmetros, CLI-06 read-only, CLI-07 códigos de falha, CLI-08 equivalência recuperação, CLI-09 latência/memória/volume; incluir reprodução controlada de BOM e resolução de caminhos no Windows. Dados sintéticos, consultas delimitadas, sem inferência inicialmente. Nenhuma instalação de skill, upgrade, execução ou autorização por este registro.

## 8. Protocolo de manutenção

Para cada nova capacidade descoberta:

1. Registrar URL oficial, data de consulta, versão documentada e requisitos.
2. Descrever a capacidade sem confundi-la com uma funcionalidade própria do WPS.
3. Localizar evidência no código, documentação, configuração ou execução. Se não localizada, manter `NOT_IDENTIFIED`.
4. Identificar integração atual, aplicação potencial, dependências, riscos e limites; atualizar linha existente ou criar ID estável novo.
5. Caso haja implementação proposta, definir teste e critérios de aceitação antes de autorizar mudanças; separar experimentos do roadmap vigente.
6. Registrar resultados com versão, commit/hash quando disponível, tipo de ensaio, escopo e evidência sanitizada; atualizar status sem reescrever histórico.
7. Atualizar o extrato público do README somente com afirmações sustentadas e revisar privacidade, licenças e prontidão do pacote.

### 8.1 Ficha de atualização (template)

```yaml
capability_id: FUT-XX
name: TBD
layer: RELATE_NATIVE # or WPS_INTEGRATION / WPF_VISUAL
upstream_url: TBD
upstream_version: UNKNOWN
review_date: YYYY-MM-DD
wps_version_or_commit: UNKNOWN
usage: NOT_IDENTIFIED
evidence_kind: DOC
evidence_refs: []
scope: TBD
limitations: []
priority: P2
proposed_next_test: TBD
qualification: NOT_RUN
maintainer_decision: PENDING
```

## 9. README excerpt — English (draft for hackathon)

### How We Use Relate

Relate 1.2.0 is the local graph database engine used by WinPersistScope Relate Edition through a controlled CLI integration. The project builds investigation snapshots from validated synthetic Windows persistence evidence and uses a property graph to inspect connected records.

| Relate capability | WinPersistScope application |
|---|---|
| Local graph engine and persistent stores | Reproducible investigation snapshots |
| Property graph, labels and properties | Structured persistence evidence |
| Typed and directed relationships | Relationship inspection and evidence correlation |
| Cypher query engine | Governed, bounded evidence retrieval |
| Graph pattern matching and bounded traversal | Guided structural investigation |

WinPersistScope adds an interactive WPF graph workspace, controlled natural-language planning, explicit human retrieval authorization, evidence binding, snapshot integrity checks, conflict-aware investigation and experimental grounded response validation. Graph visualization and policy enforcement are application-layer capabilities, not native Relate features.

**Qualification scope:** local experiments on synthetic evidence, including the G02 graph. Natural-language planning achieved 31/32 expected final pipeline decisions in the R1.4 development matrix; this is not model-only accuracy or retrieval/answer qualification. Cross-dataset generalization, large-scale performance and full distribution qualification remain pending. The current architecture does not expose unrestricted LLM-generated Cypher.

> Draft only. Recheck the exact submitted artifact, engine version, supported workflow, public evidence links and clean-environment reproducibility before including this section in the final README.

## 10. Evidence register

Repository references below point to the integration branch, which may evolve. Pin immutable commits/blob hashes in future revisions when preparing the submission. The initial inventory is documentary; not every individual code path has been independently audited.

| Ref | Source |
|---|---|
| E01 | [RELATE-1.2.0-QUALIFICATION-2026-11-22.md](https://github.com/Lukskywalkerman/WinPersistScope/blob/experimental/relate-edition-integration/docs/relate-edition/RELATE-1.2.0-QUALIFICATION-2026-11-22.md) |
| E02 | [relate-preview/README.md](https://github.com/Lukskywalkerman/WinPersistScope/blob/experimental/relate-edition-integration/relate-preview/README.md) — includes historical sections; use subsequent dated records for superseding status |
| E03 | [EVIDENCE-GRAPH-AND-JUDGE-FIRST-RUN-2026-11-18.md](https://github.com/Lukskywalkerman/WinPersistScope/blob/experimental/relate-edition-integration/docs/relate-edition/EVIDENCE-GRAPH-AND-JUDGE-FIRST-RUN-2026-11-18.md) |
| E04 | [AGENT-SMITH-NL-001.md](https://github.com/Lukskywalkerman/WinPersistScope/blob/experimental/relate-edition-integration/docs/relate-edition/AGENT-SMITH-NL-001.md) |
| E05 | [R3-CONSOLIDATION.md](https://github.com/Lukskywalkerman/WinPersistScope/blob/experimental/relate-edition-integration/docs/relate-edition/R3-CONSOLIDATION.md) |
| E06 | [RELATE-E2E-001-R21A-2026-11-26.md](https://github.com/Lukskywalkerman/WinPersistScope/blob/experimental/relate-edition-integration/docs/relate-edition/RELATE-E2E-001-R21A-2026-11-26.md) |
| E07 | [Relate Edition documentation directory](https://github.com/Lukskywalkerman/WinPersistScope/tree/experimental/relate-edition-integration/docs/relate-edition) — GRAPH/UIUX reports; individual visual reports not all reread for this matrix |
| E08 | Local R1.4 DEV analysis supplied by maintainer, 27/11/2026; SHA-256 reported: `ae87d0e2d290268f6b2d73c5e049a301dcf0aef409e46c762812d064914cb56e`. Raw operational files remain local; no public reproducibility claim. |
| E09 | [NL-EVAL-001-ROUNDS-ARCHIVE-20261128.md](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/docs/relate-edition/NL-EVAL-001-ROUNDS-ARCHIVE-20261128.md) |
| E10 | [ngce_native.py](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/relate-preview/evaluation/ngce_native.py) |
| E11 | [ngce_sequential.py](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/relate-preview/evaluation/ngce_sequential.py) |
| E12 | [Freeze candidate v0.2 README](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/docs/relate-edition/nl-eval-001/freeze-candidate-v0.2/README.md) |
| E13 | [DerivedViewContext.cs](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/relate-preview/Windows.App/DerivedViewContext.cs) |
| E14 | [query_library.py](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/relate-preview/bridge/query_library.py) |
| E15 | [native_query_safety.py](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/relate-preview/bridge/native_query_safety.py) |
| E16 | [answerability.py](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/relate-preview/bridge/answerability.py) |
| E17 | [R1.1 telemetry and semantics](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/docs/relate-edition/NL-EVAL-001-R11.md) |
| E18 | [Reconciliation v0.2 summary](https://github.com/Lukskywalkerman/WinPersistScope/blob/ce421d5799c65368cf2b56f7807324b07c02caba/docs/relate-edition/nl-eval-001/reconciliation-v0.2/SUMMARY.md) |
| O01 | [Relate official sizing and memory guide](https://relatedb.ai/docs/guides/operate/sizing-and-memory/) — prior conversation analysis; confirm details against pinned runtime before implementation |
| O02 | [Relate v1.2.0 release](https://github.com/relatedb/relate/releases/tag/v1.2.0) — upstream version reference |
| O03 | [Text to Cypher](https://relatedb.ai/docs/guides/agents/text-to-cypher/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O04 | [Model agent memory](https://relatedb.ai/docs/guides/agents/model-agent-memory/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O05 | [Agent safety](https://relatedb.ai/docs/guides/agents/agent-safety/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O06 | [Full-text and hybrid search](https://relatedb.ai/docs/guides/cypher/full-text-and-hybrid-search/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O07 | [Two processes, one store](https://relatedb.ai/docs/guides/operate/two-processes-one-store/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O08 | [Crash and recovery](https://relatedb.ai/docs/guides/operate/crash-and-recovery/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O09 | [.NET client](https://relatedb.ai/docs/guides/embed/dotnet/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O10 | [Ontology](https://relatedb.ai/docs/guides/cypher/ontology/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O11 | [Tool-call provenance](https://relatedb.ai/cookbook/tool-call-provenance/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O12 | [Agent trajectory timeline](https://relatedb.ai/cookbook/agent-trajectory-timeline/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O13 | [Drive Relate from an agent](https://relatedb.ai/docs/guides/agents/drive-relate-from-an-agent/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O14 | [Connect over MCP](https://relatedb.ai/docs/guides/agents/connect-over-mcp/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O15 | [Agent skill](https://relatedb.ai/skill.md) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O16 | [Diffable memory](https://relatedb.ai/docs/guides/agents/diffable-memory/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O17 | [Use Relate in CI](https://relatedb.ai/docs/guides/agents/use-in-ci/) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O18 | [Capability catalog](https://relatedb.ai/docs/capabilities.json) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O19 | [Samples catalog](https://relatedb.ai/docs/samples.json) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |
| O20 | [Documentation index](https://relatedb.ai/docs/llms.txt) — referência registrada a partir do estudo anterior; reconfirmar versão e conteúdo antes de implementar |

Referência comunitária C01: [Alexandre Lotti — Cybersecurity Edition, Artigo 1](https://medium.com/@lotti.alexandre/the-graph-intelligence-journey-cybersecurity-edition-137ce5208379). Texto integral fornecido pelo mantenedor e revisado; referência conceitual, separada de evidências de runtime.

### Checkpoint de produto — 30/11/2026

[Revisão LIVE 01B](PRODUCT-SPRINT-01B-LIVE-REVIEW-20261130.md): oito cenários previstos executados, zero falhas técnicas observadas, ressalvas de UX. Recuperação manual/automática, propriedades, proveniência e relações observadas; IN vazio e abstenções preservam limitações. Não implica qualificação científica, suporte multilíngue ou generalização. 01C em implementação; [Controls & Shortcuts](CONTROLS-AND-SHORTCUTS-ROADMAP.md) Sprint 02 antes da revisão LIVE combinada. UX-CMD-01–08 são backlog WPF/Desktop SPEC_ONLY, não capacidades nativas Relate; inventário de IDs existente preservado. RC1.0C pausado, DEV NO_GO/NOT_RUN.

## 11. Histórico de revisões

| Revisão | Data | Alterações | Estado |
|---|---|---|---|
| 0.1.0 | 2026-11-27 | Inventário inicial REL/WPS-REL/VIS/FUT; checkpoint R1.4; sizing/memory; backlog de guias; protocolo de manutenção e extrato README em inglês | DOCUMENTARY_INVENTORY / revisão do mantenedor pendente |
| 0.2.0 | 2026-11-28 | Guias iniciais e adicionais, FUT-13 a FUT-26, cobertura de resultados, Audit Graph/DFIR, CI e inventário ECO-01 a ECO-11 | DOCUMENTARY_INVENTORY / sem novas qualificações |
| 0.3.0 | 2026-11-28 | Reconciliação com commit ce421d5; FUT-13/24, R1.8A–B, WPF/host e freeze preparado | EXPERIMENTAL / sem promoção |
| 0.4.0 | 2026-11-28 | Referência C01 e backlog GA-01–07; Graph Analytics, exposição contextual e eficiência investigativa | SPEC_ONLY / sem novas qualificações |
| 0.5.0 | 2026-11-28 | Pausa RC1.0C, prioridade de produto, DEMO-B e GraphAcademy/LAB-006 | DOCUMENTARY / sem novas qualificações |
| 0.6.0 | 2026-11-29 | Visão graph-centric, referências C02–05, CKL-01–08 e UNI-01–08 | SPEC_ONLY / pós-hackathon; sem promoção |
| 0.7.0 | 2026-11-30 | Hermes Agent e memória relacional/procedural governada | SPEC_ONLY / pós-hackathon |

| 0.8.0 | 2026-11-30 | Checkpoint LIVE 01B, 01C/02 e referência UX-CMD | DOCUMENTARY / sem promoção |

**Fim da revisão 0.8.0.** Próxima revisão: integração NLP/visual e segundo dataset demonstrativo. Retomar pesquisa formal após hackathon; não promover R1.8B ou RC1.


## Checkpoint de produto — 2026-12-01 (revisão 0.9.0)

Observações positivas de 01C/02 relatadas pelo mantenedor: compositor, contagem de autorização automática, respostas estruturadas, ações visuais sobre evidência, exploração progressiva e catálogo de 54 comandos. Não representam aceitação visual completa, qualificação multilíngue ou promoção científica.

A investigação 02A confirmou em artefatos existentes que `stopConfirmed=true` e zero processos coexistiam com `model-active` pendente: encerrar o cliente não comprova conclusão do processamento externo. A correção de produto aguarda uma chamada já iniciada dentro do prazo existente; só libera o pedido após satisfazer os requisitos, mantendo bloqueio quando incertos. A sessão antiga permanece bloqueada, sem apagar evidências. Isso é supervisão WPS/Ollama, não capacidade nativa nova do Relate. Testes offline e build não substituem cancelamento LIVE e recuperação explícita pelo mantenedor.

Ver [relatório 02A](PRODUCT-SPRINT-02A-INTERACTION-LIFECYCLE-20261201.md). Sem novas queries, inferências, DEMO-B, LAB-005, LEVEL 2 ou promoção RC1.

| Revisão | Data | Alterações | Estado |
|---|---|---|---|
| 0.9.0 | 2026-12-01 | Refinamento de supervisão e interação 02A; observações manuais 01C/02 | OFFLINE / aceitação LIVE e recuperação pendentes |


## Checkpoint de apresentação — 2026-12-01 (revisão 0.10.0)

O mantenedor relata PASS nos dez cenários de confirmação manual do Agent SMITH, incluindo cancelamento confirmado no Planner e nova investigação sem reinício. TEST-10: 11/11 claims e fatos admitidos representados; contador 17→16. Recibos existentes corroboram os resultados no escopo registrado, sem nova execução. A falha física de Shift+F10 permanece separada da bateria; a correção 02B aguarda confirmação física. Cancelamento em Retrieval/Narrator e generalização seguem não qualificados.

[02B](PRODUCT-SPRINT-02B-FINAL-INTERACTION-POLISH-20261201.md) adiciona refinamentos de apresentação WPF: acompanhamento de conversa, seleção/cópia sob demanda, rodapé institucional, status contextual com atribuição explícita de evidência, ícone oficial local e simplificação do painel. São contribuições da aplicação, não novas capacidades nativas do Relate. Sem alteração de engine, rótulos, prompts, budgets, integridade do corpus ou gates; sem novas queries/inferências e sem segundo dataset. IMPLEMENTED_PENDING_MAINTAINER_VISUAL_REVIEW.

| Revisão | Data | Alterações | Estado |
|---|---|---|---|
| 0.10.0 | 2026-12-01 | Confirmação manual relatada e refinamentos de interação 02B | OFFLINE / revisão física e visual pendente |

## PRODUCT-SPRINT-03 checkpoint — 2026-12-02

Sprint 03 changes WPF presentation, not Relate native capabilities. Existing receipt inspection corroborates 7 relationships, 8 nodes, 6 outgoing, 1 incoming and no loops in one recorded answer. Planner 4120/56 tokens and 8192 advisory context were observed; Narrator was withheld by the unchanged conservative byte guard. No new inference, performance claim or cross-dataset qualification. See [Sprint 03 report](PRODUCT-SPRINT-03-FINAL-UX-INSTITUTIONAL-20261201.md) for provenance, limitations and review steps.
