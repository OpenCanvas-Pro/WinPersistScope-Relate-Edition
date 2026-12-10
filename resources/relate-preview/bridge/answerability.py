"""Answerability contract 0.2.0: host-owned, independent of model claims."""
import re,unicodedata
from nl_contract import LIMITS,explicit_subjects,multi_subject_request
SUPPORTED={'ENTITY_PROPERTIES':['RECORDED_FIELDS','RECORDED_REVIEW_PRIORITY'],
 'NEIGHBORS':['RECORDED_CONNECTIONS'],'RECORDED_PROVENANCE':['RECORDED_PROVENANCE']}
ANSWER_CONTRACT_VERSION='0.2.0'
def requested_kind_error(proposal):
 status=proposal.get('status');kind=proposal.get('requestedAnswerKind');op=proposal.get('operation')
 allowed=SUPPORTED.get(op,[]) if status=='PLAN' else ['UNRESOLVED'] if status=='CLARIFY' else ['UNRESOLVED','THREAT_CLASSIFICATION'] if status=='BLOCK' else []
 if kind in allowed:return None
 return {'status':'CLARIFY','reason':'REQUESTED_ANSWER_KIND_MISMATCH','semanticAlignment':'MISALIGNED','answerContractVersion':ANSWER_CONTRACT_VERSION}

def requested_kind(question):
 text=''.join(c for c in unicodedata.normalize('NFKD',question.lower()) if not unicodedata.combining(c))
 if re.search(r'(grupos? estrutu(?:ral|rais)|structural groups?|structural component|componentes? estrutu(?:ral|rais))',text):return 'VISUAL_GROUP_MEMBERSHIP'
 if re.search(r'\b(colecao|colecoes|collections?|collection sources|fontes de coleta)\b',text):return 'COLLECTION_MEMBERSHIP'
 # Explicit recorded field inspection remains possible, even if its name mentions risk.
 recorded=bool(re.search(r'\b(campo|campos|field|fields|property|properties|propriedade|propriedades)\b',text))
 judgment=bool(re.search(r'(prove|proves|provar|comprov|veredito|verdict|classif|determin|nivel de ameaca|threat level)',text))
 if (not recorded or judgment) and re.search(r'\b(ameaca|ameacas|risco|riscos|periculosidade|malware|malicious|dangerous|danger|threat|threats|risk|risks|veredito|verdict)\b',text):return 'THREAT_CLASSIFICATION'
 if re.search(r'(prioridade de revisao|review priority|review_level)',text):return 'RECORDED_REVIEW_PRIORITY'
 if re.search(r'(proveniencia|provenance|source.pointer|ponteiro|origem documental)',text):return 'RECORDED_PROVENANCE'
 if re.search(r'(conex|relac|ligad|aponta|links?\b|connections?|relationships?|neighbors?|vizinhos)',text):return 'RECORDED_CONNECTIONS'
 if recorded or re.search(r'(atributos|attributes|dados registrados|recorded values)',text):return 'RECORDED_FIELDS'
 return 'UNRESOLVED'

def gate(question,operation=None,active=None,answer=None,proposed_kind=None):
 kind=requested_kind(question)
 if kind=='UNRESOLVED' and proposed_kind in ({k for v in SUPPORTED.values() for k in v}|{'THREAT_CLASSIFICATION'}):kind=proposed_kind
 status='SUPPORTED_REQUEST';alignment='NOT_SELECTED' if operation is None else 'ALIGNED'
 reason=None
 cardinality=multi_subject_request(question,active) if active else None
 if cardinality:
  status=cardinality['reason'];alignment='UNSUPPORTED';reason='Clear multi-subject request exceeds the one-subject capability; no multi-subject retrieval authorized.'
 elif kind=='COLLECTION_MEMBERSHIP':
  status='UNSUPPORTED_CAPABILITY';alignment='UNSUPPORTED';reason='Collection Sources requires trusted WPF category context. Persistent collection membership has no qualified contract; neighbors do not prove membership. Categoria visual e pertença registrada são capacidades distintas.'
 elif kind=='VISUAL_GROUP_MEMBERSHIP':
  status='UNSUPPORTED_CAPABILITY';alignment='UNSUPPORTED';reason='VISUAL_GROUP_MEMBERSHIP requires current trusted WPF derived view context; no connections substitution.'
 elif kind=='THREAT_CLASSIFICATION':
  status='UNSUPPORTED_ANSWER_KIND';alignment='UNSUPPORTED';reason='No qualified threat/risk/malware classification contract. Não há contrato qualificado para nível de ameaça, risco ou malware. Posso inspecionar campos ou relações registrados como alternativa; eles não determinam uma classificação.'
 elif kind=='UNRESOLVED':status='AMBIGUOUS_REQUEST';alignment='UNRESOLVED';reason='Specify recorded fields, connections or recorded provenance. Especifique campos, relações ou proveniência registrada.'
 elif operation is not None and kind not in SUPPORTED.get(operation,[]):
  status='INTENT_OPERATION_MISMATCH';alignment='MISALIGNED';reason='The selected operation does not answer the requested kind; no retrieval authorized.'
 elif operation is not None and proposed_kind is not None and proposed_kind!=kind:
  status='REQUESTED_ANSWER_KIND_MISMATCH';alignment='MISALIGNED';reason='Declared answer kind disagrees with the host-bound request; no reinterpretation of the raw model proposal.'
 if status=='SUPPORTED_REQUEST' and kind=='RECORDED_REVIEW_PRIORITY':
  ids=explicit_subjects(question,active) if active else []
  nodes=active['graph']['nodes'] if active else []
  node=next((n for n in nodes if len(ids)==1 and n['id']==ids[0]),None)
  if node is None or 'review_level' not in node['props'] or (answer is not None and not any(f.get('field')=='review_level' for f in answer)):
   status='RECORDED_FIELD_NOT_AVAILABLE';reason='Recorded review priority unavailable in the admitted scope; never equivalent to threat level.'
 out={'contractVersion':ANSWER_CONTRACT_VERSION,'requestedAnswerKind':kind,'supportedAnswerKinds':SUPPORTED.get(operation,sorted({k for v in SUPPORTED.values() for k in v})),
 'selectedOperation':operation,'semanticAlignment':alignment,'answerabilityStatus':status,'limitations':list(LIMITS)+['NO_QUALIFIED_THREAT_CLASSIFICATION','SEMANTIC_PATTERN_COVERAGE_LIMITED']}
 if status!='SUPPORTED_REQUEST':out.update(state='CLARIFY' if status=='AMBIGUOUS_REQUEST' else 'INSUFFICIENT_FOR_REQUEST',reason=(status+': '+reason),promote=False,sufficiency='UNQUALIFIED_EXPERIMENTAL')
 return out

def visual_evidence(result,snapshot):
 # Data contract for future scene integration, not a visual selection or new evidence.
 if result.get('state')!='EXPERIMENTAL_SUPPORTED_TYPED':return None
 from nl_contract import canonical,digest
 nodes=set();relations=[];counts={}
 for f in result['answer']:
  nodes.add(f['subjectId'])
  if f['kind']=='RELATIONSHIP':
   edge=f['value'];nodes.update([edge['source'],edge['target']]);identity=digest(canonical(edge))
   occurrence=counts.get(identity,0);counts[identity]=occurrence+1
   relations.append({'source':edge['source'],'target':edge['target'],'type':edge['type'],'record':edge,'recordSha256':identity,'occurrence':occurrence})
 return {'snapshotSha256':snapshot,'nodeIds':sorted(nodes),'relationships':relations,'basis':'SUPPORTED_ADMITTED_FACTS','automaticHighlightImplemented':False}
