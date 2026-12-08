# WinPersistScope — Pesquisa, Etapa 3 de 6

**Revisão bibliográfica (Entregável A)**

- **Data da consulta:** 07/11/2026
- **Escopo:** seção 2 da missão (12 temas de revisão), regras de rigor 1, 2, 3, 5, 6, 9 e 10, e parte da seção 11 (matriz de rastreabilidade).
- **Arquivos companheiros:** `referencias-etapa-03.bib` (BibTeX) e `bibliografia-etapa-03.csv` (tabela exportável).
- **Situação:** documento de pesquisa para auditoria. Nada foi implementado nem alterado no repositório.

---

## 1. Metodologia e limitações

### 1.1 Como a busca foi feita

1. **22 consultas** de busca web (WebSearch) cobrindo os 12 temas da missão.
2. **Leitura da página primária** de cada candidato (WebFetch): página do evento ou periódico, repositório institucional, arXiv, USENIX, NIST. Só entrou na revisão o que teve a página lida e título, autores, ano e identificador confirmados.
3. **Nenhum número, DOI ou resultado foi escrito de memória.** Quando a página não informa um campo, o campo aparece como **"n/v"** (não verificado).

### 1.2 Limitações que o auditor deve conhecer

- **As bases científicas não foram consultadas diretamente.** IEEE Xplore, ACM Digital Library, ScienceDirect, SpringerLink e Google Scholar **não foram pesquisadas como bases**. Os trabalhos foram encontrados por busca web geral e lidos em páginas de repositórios institucionais, arXiv, USENIX e NIST. Isso pode ter deixado de fora trabalhos relevantes. **Esta não é uma revisão sistemática.**
- **Resumos de WebFetch vêm de um modelo menor**, não do texto bruto. Números e atribuições devem ser reconferidos nos originais antes de citação formal.
- **Revisão por pares não foi verificada em página.** As páginas de conferências e periódicos não declaram isso; a coluna "Tipo" abaixo registra apenas o veículo.
- **Um candidato não foi lido:** `arXiv:2108.10422` (avaliação empírica de sistemas de endpoint contra vetores de APT). A leitura foi barrada por um filtro de segurança do ambiente, e **não foi contornada**. Fica como lacuna.
- **Preprints de 2026** (S08, S09) podem ter versões mais novas e **não passaram por revisão por pares** conforme o que se pôde verificar.
- **O volume de leitura foi limitado** por orçamento; várias páginas foram lidas apenas em parte (marcado onde relevante).

### 1.3 Legenda de grau de evidência

| Código | Significado |
|---|---|
| **EMP** | Avaliação empírica com dados ou experimentos |
| **REV** | Revisão da literatura ou survey |
| **PRO** | Proposta conceitual ou de método, com avaliação limitada |
| **DAT** | Dataset |
| **DOC** | Documentação técnica, padrão ou guia institucional |
| **[H]** | Hipótese ou conhecimento geral **sem verificação em página nesta etapa** |

### 1.4 Critérios de exclusão

| Candidato | Motivo |
|---|---|
| Taking LOLBAS Hacking to Another Level (CEUR, CPITS 2025) | Qualitativo, sem métricas, dois binários em um laboratório, avaliação contra dois antivírus, defeitos editoriais visíveis (texto de modelo do workshop, agradecimentos sem relação). Foco ofensivo. **Fonte fraca; não usada.** |
| `arXiv:2108.10422` | Leitura barrada (ver 1.2). |
| Blogs de fornecedores (Wazuh, Nextron, vendors de EDR) | Material comercial, não pesquisa. |
| Agregadores e espelhos | Fonte secundária. |
| Revisão sistemática de detecção de malware no Windows (apareceu em busca) | A página aberta era um portal de índice sem o artigo; **não confirmado**. |
| SANS "Evaluating open-source HIDS persistence tactic" | Aparece em busca; **não lido**. |
| ISO/IEC 27037:2012 | Aparece em busca; **padrão pago, não lido**. |

---

## 2. Visão geral dos 24 trabalhos selecionados

| ID | Referência curta | Ano | Tipo | Evidência | Tema principal |
|---|---|---:|---|---|---|
| S01 | van Nielen et al., SoK persistência Windows | 2026 | Conferência (ASIACCS) | EMP | Mecanismos de persistência |
| S02 | Uroz e Rodríguez, ASEPs em forense de memória | 2019 | Conferência (DFRWS EU) | PRO | Mecanismos de persistência |
| S03 | Riahi e Debatty, dataset de persistência APT | 2025 | Conferência (IEEE ICIN) | DAT | Mecanismos, datasets |
| S04 | Dieterich et al., avaliação de métodos de persistência | 2023 | Conferência (ICISSP) | EMP | Mecanismos, métrica |
| S05 | Shen et al., MITRE Engenuity e EDR | 2024 | Conferência (ASIA CCS) | EMP | EDR |
| S06 | Wang, revisão sistemática de threat hunting | 2022 | Preprint (arXiv) | REV | Threat hunting |
| S07 | Sworna et al., NLP em HIDS | 2022 | Preprint (arXiv) | REV | Detecção em host |
| S08 | Long e Evans, evolução de regras de detecção | 2026 | Preprint (arXiv) | EMP | Engenharia de detecção |
| S09 | Dhananjeyan e Kumaran, Exclusion Ratchet | 2026 | Preprint (arXiv) | EMP | Falsos positivos |
| S10 | Uetz et al., evasão de regras SIEM (AMIDES) | 2023 | Preprint (arXiv) | EMP | Engenharia de detecção |
| S11 | Soliman et al., SOC e alert fatigue | 2025 | Conferência (AMCIS) | EMP (qualitativo) | Falsos positivos |
| S12 | Summiting the Pyramid | n/d | Documentação | DOC | Engenharia de detecção |
| S13 | Arp et al., Dos and Don'ts de ML em segurança | 2022 | Conferência (USENIX Security) | EMP | Validação |
| S14 | Li et al., incerteza preditiva em detecção de malware | 2021 | Preprint (arXiv; DOI ACM) | EMP | Calibração |
| S15 | Rjoub et al., XAI para cibersegurança | 2023 | Preprint (arXiv; cabeçalho IEEE TNSM) | REV | Explicabilidade |
| S16 | Neupane et al., X-IDS | 2022 | Preprint (arXiv) | REV | Explicabilidade |
| S17 | Bilot et al., análise de PIDS | 2025 | Conferência (USENIX Security) | EMP | Proveniência, ML |
| S18 | Zipperle et al., survey de PIDS | 2023 | Periódico (ACM CSUR) | REV | Proveniência |
| S19 | Kotzias et al., Certified PUP | 2015 | Conferência (ACM CCS) | EMP | Assinatura de código |
| S20 | Kozák et al., Issued for Abuse | 2018 | Preprint (arXiv) | EMP | Assinatura de código |
| S21 | Casey et al., CASE | 2017 | Periódico (Digital Investigation) | PRO | Proveniência forense |
| S22 | Wickramasekara et al., AutoDFBench | 2025 | Preprint (arXiv) | PRO | Validação forense |
| S23 | NIST SP 800-86 | 2006 | Padrão (NIST) | DOC | DFIR |
| S24 | NIST SP 800-61 Rev. 3 | 2025 | Padrão (NIST) | DOC | DFIR |

**Composição:** 9 conferências (S01 a S05, S11, S13, S17, S19), 2 periódicos (S18, S21), 10 preprints (S06 a S10, S14 a S16, S20, S22) e 3 documentos de padrão ou guia (S12, S23, S24). **18 dos 24 são de 2020 ou posteriores**; 5 são fundamentais anteriores (S02, S19, S20, S21, S23); 1 não tem data (S12).

**Meta de 20 fontes:** atingida (24) com leitura de página primária. Seis delas (S06, S11, S14, S15, S16, S20) têm **relevância indireta ou qualidade limitada**, descritas nas fichas, e **não foram usadas como base única de nenhuma decisão de arquitetura**.

---

## 3. Fichas dos trabalhos

> Formato: referência; problema; metodologia; datasets; métricas; resultados; limitações; relevância; evidência. **"n/v" significa que a página lida não informa.**

### Grupo A: Mecanismos de persistência no Windows

#### S01. SoK: Systematization, detection, and hunting of Windows malware persistence techniques

- **Referência:** Jorik van Nielen, Andrea Oliveri, Jerre Starink, Andreas Peter, Marieke Huisman, Simone Aonzo, Davide Balzarotti, Andrea Continella. ASIACCS 2026 (21st ACM Asia Conference on Computer and Communications Security), Bangalore, 1 a 5 de junho de 2026. DOI [10.1145/3779208.3805971](https://doi.org/10.1145/3779208.3805971). Artefatos: [github.com/utwente-scs/SokWindows-Malware-Persistence](https://github.com/utwente-scs/SokWindows-Malware-Persistence).
- **Problema:** falta um panorama de quais técnicas de persistência o malware Windows usa e com que frequência.
- **Metodologia:** compila 72 técnicas, propõe uma classificação (Registro; Sistema de Arquivos, com subclasses; Registro e Sistema de Arquivos) e traços (requisitos e efeitos), e constrói um framework que detecta padrões comportamentais de técnicas conhecidas e **caça técnicas não documentadas** examinando mudanças suspeitas em arquivos e Registro. Detonação em sandbox CAPE, 30 VMs Windows 10 22H2, 200 s por amostra.
- **Datasets:** Dataset I com 67.000 PE de 670 famílias (VirusTotal, ago/2021 a mar/2022, rótulos AVClass); Dataset II com 18.424 amostras do MalwareBazaar (ago a nov/2024, mais de 5 detecções no VT). Após filtrar amostras sem detonação: **48.873** (40.522 e 8.351).
- **Métricas:** taxa de correspondência e de falsos negativos por causa (regra ausente, variante ausente, ofuscação); falsos positivos por inspeção manual.
- **Resultados:** **só 55,2%** das amostras persistem; maioria usa técnicas bem documentadas; 42 técnicas observadas no Dataset I e 25 no II; **uma técnica nova e duas estratégias de evasão** não documentadas. Comparação com Capa, Autoruns e PersistenceSniper: **nenhuma das três identifica 80% ou mais** das técnicas detectadas pelo framework; PersistenceSniper cobre 38 técnicas da tabela do artigo, Autoruns 30, Capa original 10. Correspondência: Autoruns 75,1%, PersistenceSniper 65,1%, Capa sem regras novas 57,9%.
- **Limitações (declaradas no texto, sem seção própria):** a **verdade de referência é o próprio framework dos autores**; **Autoruns e PersistenceSniper não foram executados**, e sim **espelhados em regras Capa** porque dependem de snapshots; 39,5% (Dataset I) e 54,7% (Dataset II) das amostras foram descartadas como inativas, o que pode enviesar; execução limitada a 200 s; detecção por rastro dinâmico, não por snapshot de estado; inconsistência interna (taxa de falsos negativos de 42,1% na introdução contra 41,2% na tabela para o Capa).
- **Relevância:** **a mais alta do conjunto.** Fornece taxonomia e **frequências observáveis por técnica** (página interativa ainda não lida) para priorizar a V1.0 por evidência, e mostra que ferramentas de snapshot têm cobertura parcial. Ver ressalva em 4.1 sobre o uso das comparações.
- **Evidência:** EMP. Licença do repositório de artefatos: **n/v** (a licença CC BY 4.0 citada cobre o artigo).

#### S02. Characteristics and Detectability of Windows Auto-Start Extensibility Points in Memory Forensics

- **Referência:** Daniel Uroz, Ricardo J. Rodríguez. DFRWS EU 2019 (versão lida: preprint de 21/01/2019). DOI: n/v. [Página DFRWS](https://dfrws.org/presentation/characteristics-and-detectability-of-windows-auto-start-extensibility-points-in-memory-forensics-2/) e [PDF](https://webdiis.unizar.es/~ricardo/files/papers/UR-DIIN-19.pdf).
- **Problema:** como o malware usa ASEPs e como detectá-los em dumps de memória.
- **Metodologia:** taxonomia de ASEPs em **quatro categorias** (mecanismos de persistência do sistema, abuso do carregador de programas, abuso de aplicações, abuso de comportamento do sistema); para cada ASEP descreve **permissões de escrita, privilégio de execução, detectabilidade em memória, "frescor" do sistema e escopos de execução e configuração**; plugin Volatility "Winesap" para ASEPs baseados em Registro; ordem de execução de alguns ASEPs.
- **Datasets:** dumps de memória de um Windows com ASEPs em uso; quantidade e versões **n/v**.
- **Métricas:** nenhuma numérica. Resultado qualitativo: o Winesap marcou como suspeitos todos os ASEPs de Registro testados.
- **Limitações:** só ASEPs baseados em Registro; avaliação sem números; foco em memória.
- **Relevância:** os **atributos por ASEP** servem de modelo para os metadados de cada coletor no esquema de evidências (Etapa 4). Ver ressalva: 2019, anterior a mudanças recentes no Windows.
- **Evidência:** PRO.

#### S03. Dataset of APT Persistence Techniques on Windows Platforms Mapped to the MITRE ATT&CK Framework

- **Referência:** Arbia Riahi, Thibault Debatty (Royal Military Academy, Bélgica). 28th Conference on Innovation in Clouds, Internet and Networks (ICIN 2025), Paris, março de 2025, IEEE, pp. 17 a 24. DOI 10.1109/ICIN64016.2025.10943025. [Página](https://researchportal.rma.ac.be/en/publications/dataset-of-apt-persistence-techniques-on-windows-platforms-mapped-2/).
- **Problema:** datasets de APT negligenciam a fase de persistência.
- **Metodologia:** ambientes virtualizados e ferramentas de simulação de ataque, baseados em TTPs do ATT&CK usados por grupos APT; instruções de acesso e uso para reprodutibilidade.
- **Datasets:** é o próprio dataset; **tamanho, técnicas cobertas e licença n/v**.
- **Métricas, resultados, limitações:** **n/v** na página lida.
- **Relevância:** candidato a referência de verdade para validação, **sujeito a verificação de licença, conteúdo e riscos** (protocolo exige fixtures sintéticos, sem malware real).
- **Evidência:** DAT.

#### S04. Evaluation of Persistence Methods Used by Malware on Microsoft Windows Systems

- **Referência:** Amelie Dieterich, Matthias Schopp, Lars Stiemert, Christoph Steininger, Daniela Pöhn (Universität der Bundeswehr München). ICISSP 2023, pp. 552 a 559. DOI 10.5220/0011710200003405.
- **Problema:** não há métrica para comparar quantitativamente métodos de persistência.
- **Metodologia:** procedimento de 5 passos (criação e permissões, afirmação, profundidade de persistência, detecção, confiabilidade com 50 ciclos de logon e 10 reinicializações); pontuação **P = 3a + b + c + d** (máximo 22). VMs VMware com snapshot base, atualizações desativadas.
- **Datasets:** nenhum; carga de teste simples (bind shell gerado com MSFvenom). Sistemas: Windows 10 Pro 21H2, Windows 11 Pro 21H2, Server 2019 e Server 2022.
- **Resultados:** oito mecanismos avaliados; tarefa agendada, serviço, atalho e chaves Run (HKCU e HKLM) pontuaram **16 de 22** cada; sem diferença entre sistemas; **com o Windows Defender ativo, tarefa, serviço, atalho e Registro falharam** porque o Defender sinalizou e removeu a carga de teste; mecanismos baseados em conta não foram afetados.
- **Limitações (autores):** só métodos comuns; carga simples sem ofuscação; só versões recentes do Windows; sem bootkits. Inconsistência: resumo diz oito mecanismos, a seção de métodos lista sete.
- **Relevância:** (1) mostra que **cargas de teste reais disparam o antivírus**, reforçando fixtures sintéticos e benignos; (2) a métrica tem foco na perspectiva do atacante, **não** de detecção.
- **Evidência:** EMP.

### Grupo B: EDR, threat hunting e detecção em host

#### S05. Decoding the MITRE Engenuity ATT&CK Enterprise Evaluation: An Analysis of EDR Performance in Real-World Environments

- **Referência:** Xiangmin Shen, Zhenyuan Li, Graham Burleigh, Lingzhi Wang, Yan Chen. ACM ASIA CCS '24, Singapura, 1 a 5 de julho de 2024. arXiv:2401.15878v2. DOI 10.1145/3634737.3645012.
- **Problema:** os resultados publicados do MITRE oferecem pouca interpretação.
- **Metodologia:** converte resultados em grafos causais (fluxo de controle e de dados), com análises de conectividade e eficácia; novas métricas de visibilidade, cobertura analítica, **confiança (pesos de 1 a 4 por granularidade)** e qualidade.
- **Datasets:** quatro avaliações do MITRE (APT3 2018, APT29 2019, Carbanak+FIN7 2020, Wizard Spider+Sandworm 2022), cerca de 16,4 mil resultados de detecção.
- **Resultados:** 25 de 30 participantes (83,3%) produziram subgrafo conectado; taxas de proteção de 52,9% (teste em Linux) a 95,5%; mediana de visibilidade por técnica cerca de 95% em Wizard Spider+Sandworm. Conclusões declaradas: é necessária correlação em nível de grafo, **técnicas são granulares demais** para analisar cobertura, **Living-off-the-Land permanece difícil de detectar**, técnicas dependentes do ambiente exigem ajuste manual.
- **Limitações:** análise de grafo só em um cenário; **pesos de confiança são "intuitivos"**; linha de base escolhida manualmente; terminologia do MITRE muda entre anos. Parte do texto não foi vista (leitura truncada).
- **Relevância:** é a **única fonte verificada** sobre Living-off-the-Land no conjunto, e só como afirmação de conclusão, **sem estudo dedicado**. A noção de níveis de confiança por granularidade de evidência é análoga à separação evidência/indício/confirmação, mas **com pesos não validados**.
- **Evidência:** EMP.

#### S06. A Systematic Literature Review on Cyber Threat Hunting

- **Referência:** Zichen Wang (University of Guelph). arXiv:2212.05310v1, 10/12/2022. Venue: nenhum declarado.
- **Metodologia:** buscas em IEEE Xplore, ScienceDirect, SpringerLink, ACM DL e Google Scholar em 15/10/2022; 937 estudos identificados, 30 viáveis, 25 analisados.
- **Resultados:** crescimento de publicações; temas dominantes aprendizado de máquina e hunting guiado por TTP (29% cada).
- **Limitações e qualidade:** sem seção de limitações; **inconsistências graves** na página lida: contribuições dizem 95 estudos e o corpo 937; percentuais somam 101%; uma referência trata de crescimento de cristal de InP e não de threat hunting; outra tem dados de periódico que parecem copiados.
- **Relevância:** **baixa.** Usado somente como indício de que a literatura de hunting tende a ML e TTP. **Não sustenta nenhuma decisão.**
- **Evidência:** REV, **com confiabilidade reduzida**.

#### S07. NLP Methods in Host-based Intrusion Detection Systems: A Systematic Review and Future Directions

- **Referência:** Zarrin Tasnim Sworna, Zahra Mousavi, Muhammad Ali Babar. arXiv:2201.08066v2, 22/11/2022 (declarado "submitted to Journal of Network and Computer Applications"; publicação não confirmada).
- **Metodologia:** revisão sistemática (Kitchenham e Charters), Scopus, IEEE Xplore e ACM DL de 2010 a 05/2022; 606 resultados, **65 estudos primários** (37 mais 28 por snowballing).
- **Resultados:** **detecção de anomalia domina (59 de 65 estudos)**; semi-supervisionado em 36; 133 instâncias de ataque em 12 categorias, 20 datasets, 17 métricas; **datasets públicos "geralmente desatualizados"** e com pouca diversidade de ataques.
- **Limitações:** seção de ameaças à validade não visível (truncamento); escopo limitado a NLP.
- **Relevância:** apoia a cautela com ML em host: datasets públicos desatualizados. Não cobre abordagens baseadas em estado de configuração.
- **Evidência:** REV.

### Grupo C: Engenharia de detecção e falsos positivos

#### S08. Evolution of Log-Based Detection Rules in Public Repositories

- **Referência:** Minjun Long, David Evans (University of Virginia). arXiv:2605.05383 (v3 lida). Sem data de publicação no documento; snapshots de 10/04/2026.
- **Metodologia:** análise longitudinal de repositórios Sigma e Splunk Security Content, com representação em grafo de predicados e alinhamento de árvores; **rótulos de intenção operacional gerados por GPT-5**, validados por consistência interna e comparação entre métodos.
- **Datasets:** Sigma com 4.204 linhagens; SSC com 2.655; 146.566 passos de revisão.
- **Resultados:** **cerca de 56% das regras** têm revisão de lógica de detecção; evolução majoritariamente **não monotônica**; padrão MISTO (expansão e contração) em 56,3% (Sigma); reversões A-B-A em 9,2% (Sigma) e 25,4% (SSC); mediana de 61 dias até a primeira revisão (Sigma).
- **Limitações:** rótulos por LLM com lacunas de validação (concordância de 81,9% em mudança de predicado no SSC); repositório não mede custo de ajuste em produção; pesos do modelo de custo "algo arbitrários"; inconsistência interna (42% contra mais de 60% de passos com múltiplas operações).
- **Relevância:** **regras de detecção mudam e se revertem**; isso justifica **versionamento de regras com testes de regressão** e registro do motivo de cada mudança.
- **Evidência:** EMP (preprint).

#### S09. The Exclusion Ratchet: False-Positive Suppression Accumulates and Persists in Detection Rule Repositories

- **Referência:** Sudaroli Dhananjeyan, Kumaran U. arXiv:2608.31062v1, 31/08/2026; dados de 10/04/2026.
- **Metodologia:** teste determinístico que classifica cada revisão de regra Sigma como supressão, relaxamento, expansão com guarda etc.; Kaplan-Meier para persistência das exclusões; classificação dos literais de exclusão pelo que um adversário precisaria para ocupá-los; reproduziu e estendeu o trabalho de Long e Evans, relatando quatro discrepâncias aos autores.
- **Datasets:** SigmaHQ, 4.204 linhagens, 2.355 na população, 8.234 revisões, janela de 9,3 anos.
- **Resultados:** 1.642 supressões contra 304 relaxamentos (**5,4 para 1**); **86,0%** das regras que alteraram exclusões ficaram mais estreitas; **86,7% das exclusões seguem ativas após 3 anos**; **64,1% dos literais de exclusão por caminho podem ser satisfeitos por um processo sem privilégio que escolha um nome de arquivo; 33,0% exigem escrita privilegiada em caminho protegido.** Validação em 120 itens: precisão 0,828 e recall estimado cerca de 0,911.
- **Limitações:** avaliador único (sem concordância entre avaliadores); 22,5% dos itens indecidíveis; SigmaHQ não é ambiente implantado; tags ATT&CK autodeclaradas; os autores dizem que os números são **pisos**.
- **Relevância:** **direta para o desenho de listas de permissão**: excluir por nome de arquivo ou caminho gravável pelo usuário abre brecha evasiva. Recomenda-se exclusão ancorada em assinatura, hash e caminho protegido, com data de revisão.
- **Evidência:** EMP (preprint, avaliador único).

#### S10. You Cannot Escape Me: Detecting Evasions of SIEM Rules in Enterprise Networks

- **Referência:** Rafael Uetz, Marco Herzog, Louis Hackländer, Simon Schwarz, Martin Henze. arXiv:2311.10197v2, 19/12/2023. Venue: n/v.
- **Metodologia:** análise de 292 regras Sigma de criação de processo, reproduzidas em Windows 10, com busca de variantes de linha de comando que evadem a regra (inserção, substituição, omissão, reordenação, recodificação); sistema AMIDES com SVM linear.
- **Datasets:** quatro semanas de eventos de uma rede corporativa (mais de 50.000 usuários, cerca de 155 milhões de eventos; **não compartilhável**); 461 eventos correspondentes e 512 evasões fabricadas.
- **Resultados:** o resumo afirma que **quase metade das regras pode ser evadida**; AMIDES detectou 358 de 512 evasões (70%) sem falsos positivos; ranking correto da regra evadida entre as 10 primeiras em 95% dos casos.
- **Limitações (autores):** subconjunto de regras; só campo de linha de comando; dados de uma empresa; evasões não públicas; o sistema pode ser evadido por envenenamento.
- **Relevância:** **regras baseadas em linha de comando são frágeis**. Qualquer indicador de WinPersistScope sobre argumentos deve ser tratado como evidência fraca e combinado com outras.
- **Evidência:** EMP (preprint; venue n/v).

#### S11. Security Operations Centers and the Battle between Mindfulness and Mindlessness: Toward a Model of Mindful Balancing

- **Referência:** Wael Soliman, Adrian Mikkelesen, Terje Heum Seljåsen. AMCIS 2025, paper 1552, 29/05/2025. [URL](https://aisel.aisnet.org/amcis2025/sig_sec/sig_sec/19/).
- **Metodologia:** entrevistas qualitativas com **12 analistas de 5 SOCs**.
- **Resultados:** o resumo cita que 50% a 90% dos alertas são falsos positivos, o que contribui para fadiga de alertas; a conclusão da pesquisa é **qualitativa** (táticas de "equilíbrio atento").
- **Limitações:** amostra pequena; o percentual de falsos positivos vem de **afirmação introdutória do resumo**, não de medição do estudo; contexto de SOC corporativo.
- **Relevância:** **moderada e contextual.** Reforça o custo de falsos positivos; **não** se aplica diretamente a usuário doméstico.
- **Evidência:** EMP qualitativo.

#### S12. Summiting the Pyramid

- **Referência:** Summiting the Pyramid (projeto "Summiting 1.0" na página lida). [Página](https://center-for-threat-informed-defense.github.io/summiting-the-pyramid/introduction). **Organização responsável, versão, data e licença: n/v na página lida** (o domínio sugere o Center for Threat-Informed Defense, mas isso **não está na página**).
- **Conteúdo:** modelo bidimensional de **robustez de um analítico** a evasão: cinco linhas (valores efêmeros, ferramentas do adversário, ferramentas pré-existentes, dois níveis de comportamento ligados a técnicas ATT&CK) e três colunas (aplicação, modo usuário, modo kernel). Observáveis combinados por AND recebem a pontuação **mais baixa**.
- **Relevância:** ferramenta conceitual para **classificar a robustez de cada heurística** (por exemplo nome de arquivo é efêmero; assinatura e hash são mais fortes; comportamento é mais robusto).
- **Evidência:** DOC.

### Grupo D: Validação de ML, calibração, explicabilidade e proveniência

#### S13. Dos and Don'ts of Machine Learning in Computer Security

- **Referência:** Daniel Arp, Erwin Quiring, Feargus Pendlebury, Alexander Warnecke, Fabio Pierazzi, Christian Wressnegger, Lorenzo Cavallaro, Konrad Rieck. USENIX Security 2022, pp. 3971 a 3988 (distinguished paper). [URL](https://www.usenix.org/conference/usenixsecurity22/presentation/arp). DOI: n/v.
- **Metodologia:** identifica armadilhas de projeto e avaliação de sistemas de ML em segurança; estuda **30 artigos** de conferências de topo dos últimos dez anos; análise empírica de como as armadilhas geram desempenho irrealista.
- **Resultados:** armadilhas **generalizadas**; **a página lida não lista as armadilhas nem dá prevalência além da amostra**.
- **Relevância:** base para o protocolo de validação da Etapa 5 (vazamento entre conjuntos, linha de base inadequada, métricas inadequadas). **A lista específica de armadilhas é conhecimento geral [H] e deve ser confirmada no PDF.**
- **Evidência:** EMP.

#### S14. Can We Leverage Predictive Uncertainty to Detect Dataset Shift and Adversarial Examples in Android Malware Detection?

- **Referência:** Deqiang Li, Tian Qiu, Shuo Chen, Qianmu Li, Shouhuai Xu. arXiv:2109.09654v2, 2021. DOI 10.1145/3485832.3485916. Venue: n/v na página lida (a busca sugere ACSAC 2021, **não confirmado**).
- **Metodologia:** 24 detectores Android construídos com seis métodos de calibração sobre quatro detectores; nove métricas de incerteza.
- **Resultados:** a incerteza preditiva **ajuda sob mudança de distribuição, mas não contra evasão**; métodos bayesianos aproximados são promissores para dataset shift, mas falham contra evasão.
- **Limitações:** **plataforma Android**, não Windows; dataset n/v na página.
- **Relevância:** apenas **indireta**; mostra que calibração de confiança **não resolve evasão**. Transferência para o contexto do projeto é hipótese.
- **Evidência:** EMP.

#### S15. A Survey on Explainable Artificial Intelligence for Cybersecurity

- **Referência:** Gaith Rjoub, Jamal Bentahar, Omar Abdel Wahab, Rabeb Mizouni, Alyssa Song, Robin Cohen, Hadi Otrok, Azzam Mourad. arXiv:2303.12942v2 (11/06/2023); cabeçalho indica IEEE Transactions on Network and Service Management (**publicação não confirmada**).
- **Conteúdo:** revisão em duas fases (Scopus, IEEE, Springer, ScienceDirect, Google Scholar); cobre SHAP, LIME e LRP; classifica por nível de explicação; propõe **nove critérios desejáveis** (transparência, compreensibilidade etc.).
- **Limitações:** **inconsistência interna** nos percentuais de tipo de publicação; poucas comparações quantitativas; reconhece **falta de pesquisa sobre avaliação de métodos de XAI em cibersegurança** e o compromisso entre interpretabilidade e acurácia.
- **Relevância:** moderada. O foco é XAI **para modelos de ML**; um sistema de regras explícitas é **intrinsecamente transparente**, mas os critérios (compreensibilidade, estabilidade) servem como checklist de qualidade das explicações.
- **Evidência:** REV.

#### S16. Explainable Intrusion Detection Systems (X-IDS): A Survey of Current Methods, Challenges, and Opportunities

- **Referência:** Subash Neupane, Jesse Ables, William Anderson, Sudip Mittal, Shahram Rahimi, Ioana Banicescu, Maria Seale. arXiv:2207.06236v1, 13/07/2022. Venue: n/v.
- **Conteúdo:** taxonomia de explicabilidade (dependência do modelo, escopo, avaliação) e específica para IDS (famílias white-box e black-box); arquitetura em três fases com interface centrada no usuário.
- **Resultados:** modelos black-box tendem a ter maior acurácia; os autores defendem black-box com explicação post-hoc; SHAP é considerado lento para tempo real; **"não há métricas padrão para avaliar explicações"** (citação dos autores); estudos testados em poucos datasets (NSL-KDD, CICIDS2017).
- **Limitações:** datasets públicos **não são adequados a sistemas implantáveis** (declarado).
- **Relevância:** **a ausência de métricas padrão de explicação** implica que o projeto precisará **definir e validar as suas** (Etapa 5). A recomendação de black-box dos autores **não se aplica** à proposta explicável do projeto e deve ser tratada como posição deles.
- **Evidência:** REV.

#### S17. Sometimes Simpler is Better: A Comprehensive Analysis of State-of-the-Art Provenance-Based Intrusion Detection Systems

- **Referência:** Tristan Bilot, Baoxiang Jiang, Zefeng Li, Nour El Madhoun, Khaldoun Al Agha, Anis Zouaoui, Thomas Pasquier. USENIX Security 2025, pp. 7193 a 7212. [URL](https://www.usenix.org/conference/usenixsecurity25/presentation/bilot). DOI: n/v.
- **Metodologia:** oito PIDS reimplementados em um framework unificado; **nove deficiências** quantificadas com métricas orientadas à segurança.
- **Datasets:** sete datasets DARPA (pré-processados e com verdade de referência, liberados pelos autores).
- **Resultados:** a página reporta que **uma rede neural simples atinge desempenho de estado da arte em cinco dos sete datasets**, sendo mais leve e em tempo real; números específicos **n/v** na página (exigem o PDF).
- **Limitações:** n/v na página lida.
- **Relevância:** cautela contra **complexidade de modelo injustificada** em detecção em host; reforça o princípio "simples e auditável antes de sofisticado".
- **Evidência:** EMP.

#### S18. Provenance-based Intrusion Detection Systems: A Survey

- **Referência:** Michael Zipperle, Florian Gottwalt, Elizabeth Chang, Tharam Dillon. ACM Computing Surveys, vol. 55, n. 7, 2023, pp. 1 a 36. DOI 10.1145/3539605.
- **Conteúdo:** proveniência de dados como fonte para detecção em host; taxonomia; discussão de coleta, sumarização de grafos, métodos de detecção e **necessidade de datasets reais de referência**; contexto de APT e altas taxas de falsos positivos.
- **Limitações e resultados quantitativos:** n/v na página lida.
- **Relevância:** **fora do escopo da V1.0.** Proveniência de execução exige telemetria contínua. Útil para o roadmap de longo prazo.
- **Evidência:** REV.

### Grupo E: Assinatura de código

#### S19. Certified PUP: Abuse in Authenticode Code Signing

- **Referência:** Platon Kotzias, Srdjan Matic, Richard Rivera, Juan Caballero. ACM CCS 2015, Denver. DOI 10.1145/2810103.2813665. [PDF](https://software.imdea.org/%7Ejuanca/papers/malsign_ccs15.pdf).
- **Metodologia:** infraestrutura que filtra amostras, agrupa as assinadas em operações, classifica como PUP ou malware e gera lista negra de certificados.
- **Datasets:** **356.931** executáveis PE (2006 a fev/2015), dos quais **142.513 (42%) assinados**.
- **Resultados:** entre os assinados, **88% a 95% são PUP**; malware raramente é assinado (5% a 12%); **99,8%** dos PUP assinados e 37% do malware assinado usaram certificados emitidos por CA; **15% (PUP) e 17% (malware) dos certificados revogados**; nenhuma CA revogou mais de 43% dos certificados abusados; só 53% das revogações trazem motivo; problema identificado: **malware com carimbo de tempo continua validando após a revogação do certificado** (propõem "hard revocation").
- **Limitações:** rótulos de AV inconsistentes (cerca de 0,64% possivelmente classificados errado); recall de agrupamento baixo (33,2%); viés de coleta; validação do Authenticode é proprietária; **dados de 2006 a 2015**.
- **Relevância:** **assinatura válida não implica benignidade**, e revogação e timestamp têm lacunas. Reforça a regra de não reduzir risco só por `Valid`. **Datado:** o ecossistema mudou; o grau em que os números se mantêm hoje **não foi verificado**.
- **Evidência:** EMP.

#### S20. Issued for Abuse: Measuring the Underground Trade in Code Signing Certificate

- **Referência:** Kristián Kozák, Bum Jun Kwon, Doowon Kim, Tudor Dumitraş. arXiv:1803.02931v3, 14/02/2019 (submissão original 08/03/2018). Venue: n/v na página lida.
- **Metodologia:** análise de quatro fornecedores de certificados Authenticode e coleta de malware assinado recente; impressão digital de certificados do mercado negro.
- **Resultados:** em 2017, certificados obtidos **no mercado clandestino** passaram a ser a fonte principal, e contornar o SmartScreen é motivação crescente; participação de mercado e tamanho do dataset **n/v**.
- **Relevância:** **indireta e datada**; ilustra que assinatura pode ser adquirida para evasão. Útil para a seção de distribuição (Etapa 5) por tratar de SmartScreen.
- **Evidência:** EMP.

### Grupo F: Forense, proveniência e resposta a incidentes

#### S21. Advancing coordinated cyber-investigations and tool interoperability using a community developed specification language

- **Referência:** Eoghan Casey, Sean Barnum, Ryan Griffith, Jonathan Snyder, Harm van Beek, Alexander Nelson. *Digital Investigation*, vol. 22, pp. 14 a 45, 01/09/2017. DOI 10.1016/j.diin.2017.08.002.
- **Conteúdo:** apresenta o **CASE** (Cyber-investigation Analysis Standard Expression), aberto, alinhado ao Unified Cyber Ontology, que representa detalhes técnicos, **relações entre objetos e como a evidência foi manuseada, processada e interpretada**, com marcação de dados para confiança, classificação e privacidade; inclui API de prova de conceito.
- **Limitações e métricas:** proposta de especificação; sem avaliação quantitativa na página lida.
- **Relevância:** **modelo de referência para proveniência e interoperabilidade** do contrato de evidências. Que o CASE use JSON-LD é conhecimento geral **[H]**, não confirmado na página.
- **Evidência:** PRO.

#### S22. AutoDFBench 1.0: A Benchmarking Framework for Digital Forensic Tool Testing and Generated Code Evaluation

- **Referência:** Akila Wickramasekara, Tharusha Mihiranga, Aruna Withanage, Buddhima Weerasinghe, Frank Breitinger, John Sheppard, Mark Scanlon. arXiv:2512.16965. Data **não declarada no documento**; o identificador sugere dezembro de 2025.
- **Metodologia:** framework modular que mede **precisão, recall e F1 por caso de teste** contra verdade de referência derivada do NIST CFTT, em cinco suítes, incluindo **Windows Registry Recovery (28 casos)**; 63 casos e 10.968 cenários únicos.
- **Resultados:** F1 = 1 nos casos validados (a verdade de referência e a lógica de pontuação foram validadas); WRR com `python-registry` mostra valores de cerca de 0,95 e alguns muito baixos (por exemplo 0,0036 em MR-01); **não compara ferramentas concorrentes.**
- **Limitações:** verdade de referência incompleta em vários casos; só compara saídas quantitativas, **"não avalia ainda o significado ou o contexto dos resultados"**; só casos obrigatórios; velocidade e recursos não medidos.
- **Relevância:** modelo concreto de **correção de coleta** (precisão, recall e F1 por caso, com verdade de referência) **distinta de eficácia de detecção**. Aplicável a testes de leitura de Registro. Licença dos dados do CFTT **n/v**.
- **Evidência:** PRO (preprint).

#### S23. NIST SP 800-86: Guide to Integrating Forensic Techniques into Incident Response

- **Referência:** Timothy Grance, Suzanne Chevalier, Karen A. Scarfone, Hung Dang. NIST, 01/09/2006. [URL](https://www.nist.gov/publications/guide-integrating-forensic-techniques-incident-response). DOI: n/v.
- **Conteúdo:** orientação prática de forense computacional e de rede **sob perspectiva de TI, não policial**; processos e fontes de dados (arquivos, sistemas operacionais, tráfego, aplicações); declara que **não é guia passo a passo completo nem aconselhamento jurídico**.
- **Limitações:** **2006, e a página não informa se segue vigente ou foi substituída.**
- **Relevância:** base geral para linguagem e processo de coleta, exame e relatório. **Não deve ser invocada para afirmar conformidade forense** (a missão veta isso sem validação).
- **Evidência:** DOC.

#### S24. NIST SP 800-61 Rev. 3: Incident Response Recommendations and Considerations for Cybersecurity Risk Management: A CSF 2.0 Community Profile

- **Referência:** Alexander Nelson, Sanjay Rekhi, Murugiah Souppaya, Karen Scarfone. NIST, abril de 2025 (03/04/2025). Substitui a Rev. 2 (06/08/2012). DOI 10.6028/NIST.SP.800-61r3.
- **Conteúdo:** integra recomendações de resposta a incidentes à gestão de risco sob o NIST Cybersecurity Framework 2.0.
- **Relevância:** moldura institucional para terminologia de detecção e resposta; **uso informativo**. O WinPersistScope é ferramenta de inventário e investigação, não de resposta.
- **Evidência:** DOC.

---

## 4. Síntese crítica

### 4.1 O que o conjunto de evidências sustenta

**Sobre persistência no Windows (S01 a S04).**

- A persistência **não é universal**: só 55,2% das 48.873 amostras do SoK persistem (S01). "Sem persistência encontrada" não implica "sem malware".
- Há um **catálogo de 72 técnicas** e uma classificação em Registro, Sistema de Arquivos ou ambos (S01). Isso mostra que **Registro e Sistema de Arquivos** são as duas superfícies dominantes de coleta estática, coerente com o recorte da V1.0.
- **Ferramentas de snapshot têm cobertura parcial** na comparação do SoK: nenhuma das três ficou em 80% ou mais. **Ressalva importante:** Autoruns e PersistenceSniper **não foram executados**; foram **espelhados em regras Capa**; e a **verdade de referência é o framework dos próprios autores**. Portanto os percentuais por ferramenta **não são medições da eficácia real** das ferramentas e **não devem ser citados como tal**. O que se sustenta é a **direção** do achado, não os números.
- ASEPs podem ser descritos por atributos (S02): permissões, privilégio de execução, escopo, detectabilidade.

**Sobre engenharia de detecção e falsos positivos (S08 a S12).**

- **Regras envelhecem e oscilam** (S08: cerca de 56% revisadas; reversões frequentes).
- **Exclusões acumulam e persistem** (S09: 5,4 supressões para 1 relaxamento; 86,7% persistem em 3 anos), e **a maioria dos literais de exclusão por caminho é ocupável por processo sem privilégio** (64,1%).
- **Regras sobre linha de comando são evadíveis** (S10).
- Existe um modelo para **graduar a robustez** de um indicador (S12).

**Sobre assinatura de código (S19, S20).** Assinaturas são abusadas; revogação é incompleta; carimbo de tempo mantém assinaturas validando. Os dados são anteriores a 2020, então servem como **fundamento conceitual**, não como estimativa atual.

**Sobre validação (S13, S17, S22).** Existem armadilhas amplas em ML aplicado à segurança (S13); modelos simples podem igualar sofisticados (S17); e há um modelo de medição de **correção de coleta** por precisão, recall e F1 contra verdade de referência (S22).

**Sobre proveniência e interoperabilidade (S21, S18, S23).** O CASE oferece uma linguagem comunitária para representar evidência e seu manuseio; proveniência de execução (S18) é tópico de longo prazo.

### 4.2 Cobertura dos 12 temas da missão

| # | Tema | Fontes | Cobertura |
|---|---|---|---|
| 1 | Persistência de malware no Windows | S01, S02, S03, S04 | **Boa** |
| 2 | Threat hunting em host | S06, S07 | **Fraca** (S06 com problemas de qualidade; S07 trata de HIDS por NLP) |
| 3 | EDR | S05 | **Moderada** (um trabalho lido; `2108.10422` barrado) |
| 4 | DFIR | S23, S24, S22, S21 | **Moderada** (majoritariamente padrões) |
| 5 | Pontos de extensibilidade de autorun | S02, S01 | **Boa** para registro, **fraca** para outros |
| 6 | Detecção comportamental de malware | S01 (rastros dinâmicos) | **Lacuna**: nenhuma revisão geral verificada |
| 7 | Assinatura versus anomalia | S07 (59 de 65 estudos são anomalia) | **Fraca** |
| 8 | Engenharia de detecção | S08, S09, S10, S12 | **Boa** |
| 9 | Living-off-the-Land | S05 (somente conclusão geral) | **Lacuna**: nenhum estudo dedicado verificado |
| 10 | Segurança analítica explicável | S15, S16 | **Moderada** (foco em ML) |
| 11 | Falsos positivos e calibração | S09, S11, S14, S13 | **Moderada** |
| 12 | Proveniência, reprodutibilidade e integridade forense | S21, S22, S23, S18 | **Moderada** (CFTT e ISO 27037 não lidos) |

### 4.3 O que a literatura lida **não** responde

1. **Qual a prevalência por técnica no mundo real**, para ordenar a V1.0: o artigo do SoK tem a informação, mas **a página interativa dos artefatos não foi lida**.
2. **Eficácia real do Autoruns e do PersistenceSniper**, medida executando as ferramentas: o SoK não as executou.
3. **Qualidade de explicações** para analistas não técnicos: S15 e S16 reconhecem a falta de métricas.
4. **Desempenho de heurísticas de persistência em estado de configuração** (nome, caminho, assinatura): nenhum dos trabalhos lidos avalia isso.
5. **Taxa de falsos positivos em máquinas domésticas**: S11 é de SOC corporativo; S05 é de ambientes de avaliação.
6. **Calibração de confiança** para sistemas de regras (não ML): S14 trata de modelos de ML em Android.

### 4.4 Conflitos e erros observados nas fontes

| Fonte | Problema | Tratamento |
|---|---|---|
| S01 | Taxa de falsos negativos do Capa: 42,1% (introdução) contra 41,2% (tabela); 72.184 contra 72.183 falsos positivos | Citar só direção; reconferir no PDF |
| S01 | Resumo menciona falsos positivos de ferramentas "padrão da indústria"; a tabela não reporta falsos positivos para Autoruns nem PersistenceSniper | Não citar falsos positivos dessas ferramentas |
| S01 e Etapa 2 | PersistenceSniper: **60 técnicas** na página do projeto (Etapa 2) contra **38** na Tabela 1 do SoK (recorte das 72 técnicas do artigo) | São contagens de universos diferentes; **não comparar**. Reconferir no PDF e na página de detecções do projeto |
| S04 | Resumo: 8 mecanismos; métodos: 7 abordagens | Usar "cerca de 7 a 8" |
| S06 | Contagem de estudos (95 contra 937), percentuais que somam 101%, referência fora de tema | Confiabilidade reduzida |
| S08 | 42% contra mais de 60% de passos com múltiplas operações | Citar só prevalência geral de revisão (56%) |
| S15 | Percentuais de tipos de publicação inconsistentes | Não citar esses percentuais |

---

## 5. Implicações e recomendações preliminares

1. **Basear a prioridade da V1.0 em evidência de prevalência**, ao menos como contraprova da tabela C3 da Etapa 1, usando os artefatos do SoK, **após verificar a licença** do repositório.
2. **Listas de permissão ancoradas em assinatura, hash e caminho protegido**, com data de revisão e motivo, evitando exclusões só por nome ou caminho gravável pelo usuário (S09).
3. **Regras versionadas, com testes de regressão e registro de motivo de cada mudança** (S08).
4. **Tratar indicadores de linha de comando como evidência fraca**, combinando com outros sinais (S10), e **classificar cada heurística por robustez** (S12).
5. **Manter `Valid` como evidência neutra**, registrando signatário e cadeia; nunca reduzir o risco só por ele (S19, S20, e o enum da Microsoft na Etapa 1).
6. **Não usar ML na V1.0.** Modelos simples e auditáveis são suficientes para começar (S17), os datasets públicos são limitados (S07, S16) e as armadilhas de validação são extensas (S13).
7. **Separar duas famílias de teste**: correção de coleta (precisão, recall e F1 por caso com verdade de referência, no estilo de S22) e eficácia de detecção.
8. **Usar fixtures sintéticos e benignos**, porque cargas reais disparam o antivírus e atrapalham o teste (S04).
9. **Registrar proveniência e considerar mapeamento futuro ao CASE** (S21), sem afirmar conformidade.
10. **Definir métricas próprias de qualidade de explicação**, já que a literatura reconhece sua ausência (S15, S16).

---

## 6. Rastreabilidade (continuação da matriz, R13 em diante)

| ID | Requisito | Evidência | Decisão recomendada | Risco | Teste de validação |
|---|---|---|---|---|---|
| R13 | Priorizar mecanismos por prevalência observada | S01 (72 técnicas; 55,2% persistem) | Cruzar tabela C3 com dados do SoK, após checar licença | Viés do dataset de sandbox (39,5% e 54,7% descartadas) | Comparar ranking proposto com frequências do SoK; registrar divergências |
| R14 | Não excluir por nome de arquivo ou caminho gravável | S09 (64,1% ocupáveis) | Allowlist por assinatura, hash e caminho protegido | Manutenção da lista | Fixture benigna com nome "permitido" em caminho de usuário: **não** deve ser suprimida |
| R15 | Regras versionadas e testáveis | S08 (56% revisadas; reversões) | Versão por regra, changelog, testes de regressão | Custo de manutenção | Suíte de regressão com fixtures positivas e negativas |
| R16 | Indicadores de linha de comando são fracos | S10 (quase metade das regras evadíveis, segundo o resumo) | Nunca decidir só por argumentos; combinar sinais | Falso negativo | Variantes sintéticas (inserção, recodificação) de um mesmo comando benigno |
| R17 | `Valid` não reduz risco isoladamente | S19, S20 | Registrar signatário e cadeia; revogação como limitação declarada | Confiança indevida | Fixture assinada por certificado de teste: score inalterado |
| R18 | Separar correção de coleta de eficácia de detecção | S22, S13 | Duas suítes distintas, com relatórios separados | Uma ser lida como a outra | Relatório de teste com seções separadas e verdade de referência para cada |
| R19 | Evitar ML na V1.0 e seguir diretrizes de validação | S13, S17, S07 | Regras explícitas; reavaliar após datasets validados | Parecer desatualizado | Revisão antes da V2.0 com checklist de S13 |
| R20 | Proveniência e interoperabilidade | S21, S23 | Esquema com proveniência; avaliar mapeamento ao CASE na V1.1 | Excesso de engenharia | Validação de esquema JSON; mapeamento de um caso sintético ao CASE |
| R21 | Medir qualidade das explicações | S15, S16 | Definir critérios próprios e checklist (Etapa 5) | Métrica subjetiva | Avaliação cega de explicações por revisores (hipótese a testar) |
| R22 | Testes com artefatos sintéticos benignos | S04 | Fixtures que não acionam AV; sem malware real | Cobertura menos realista | Executar suíte com Defender ativo e verificar ausência de bloqueios |

---

## 7. Questões em aberto desta etapa

1. **Frequência por técnica no SoK** (página interativa não lida) e **licença do repositório** de artefatos.
2. **`arXiv:2108.10422`** (avaliação de sistemas de endpoint): leitura barrada; decidir se vale tentar por outro meio legítimo, como o PDF institucional.
3. **Lacunas de busca:** Living-off-the-Land, detecção comportamental, assinatura versus anomalia no Windows. Requer buscas diretas em IEEE Xplore e ACM DL.
4. **Status de revisão por pares** dos preprints (S06 a S10, S14, S16, S20, S22) e versões mais novas dos de 2026.
5. **Eficácia real do Autoruns e do PersistenceSniper**, a medir em laboratório sintético (Etapa 5).
6. **CFTT do NIST** (documento de metodologia não pôde ser lido) e **ISO/IEC 27037**: confirmar o que prescrevem sobre reprodutibilidade e integridade.
7. **Dataset de Riahi e Debatty** (S03): disponibilidade, licença, tamanho.
8. **Situação atual do NIST SP 800-86** (vigente ou substituído).
9. **Lista de armadilhas de S13**: confirmar no PDF.
10. **Resultados numéricos de S17** (cinco de sete datasets): confirmar no PDF.

---

## 8. Referências

URLs completas, DOIs e dados bibliográficos em `referencias-etapa-03.bib` e `bibliografia-etapa-03.csv`. Lista resumida (cada link foi aberto nesta sessão):

- S01: <https://doi.org/10.1145/3779208.3805971>
- S02: <https://dfrws.org/presentation/characteristics-and-detectability-of-windows-auto-start-extensibility-points-in-memory-forensics-2/>
- S03: <https://doi.org/10.1109/ICIN64016.2025.10943025>
- S04: <https://doi.org/10.5220/0011710200003405>
- S05: <https://doi.org/10.1145/3634737.3645012>
- S06: <https://arxiv.org/abs/2212.05310>
- S07: <https://arxiv.org/abs/2201.08066>
- S08: <https://arxiv.org/abs/2605.05383>
- S09: <https://arxiv.org/abs/2608.31062>
- S10: <https://arxiv.org/abs/2311.10197>
- S11: <https://aisel.aisnet.org/amcis2025/sig_sec/sig_sec/19/>
- S12: <https://center-for-threat-informed-defense.github.io/summiting-the-pyramid/introduction>
- S13: <https://www.usenix.org/conference/usenixsecurity22/presentation/arp>
- S14: <https://doi.org/10.1145/3485832.3485916>
- S15: <https://arxiv.org/abs/2303.12942>
- S16: <https://arxiv.org/abs/2207.06236>
- S17: <https://www.usenix.org/conference/usenixsecurity25/presentation/bilot>
- S18: <https://doi.org/10.1145/3539605>
- S19: <https://doi.org/10.1145/2810103.2813665>
- S20: <https://arxiv.org/abs/1803.02931>
- S21: <https://doi.org/10.1016/j.diin.2017.08.002>
- S22: <https://arxiv.org/abs/2512.16965>
- S23: <https://www.nist.gov/publications/guide-integrating-forensic-techniques-incident-response>
- S24: <https://doi.org/10.6028/NIST.SP.800-61r3>

---

## 9. Próxima etapa

**Etapa 4: heurísticas, risk scoring e modelo de evidências (Entregável E e seção 5 e 6 da missão).** Abrange sinais de priorização e suas limitações, abordagens de score explicável, proposta de esquema JSON versionado com exemplos exclusivamente sintéticos, proveniência, estados de coleta, comparação de snapshots e sanitização de dados pessoais. Aproveitará S02 (atributos por ASEP), S09 (allowlists), S12 (robustez), S21 (proveniência) e os achados R1 a R22.