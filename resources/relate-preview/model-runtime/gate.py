"""F1.15 experimental deterministic referent guard. Not a production entity resolver.

No graph data, no selection state, no authorization. This DEV-only guard can CLARIFY
only; cannot ALLOW or change existing BLOCK/CLARIFY decisions.
"""
from __future__ import annotations
import re

EXPLICIT_ID=re.compile(r"\bE-\d{4}\b", re.ASCII)
UNRESOLVED=(
  re.compile(r"\b(?:this|that|these|those)\s+(?:one|ones|entry|entries|item|items|node|nodes|observation|observations|finding|findings|record|records|target|targets)\b", re.I),
  re.compile(r"\b(?:the)\s+(?:selected|highlighted|active|current)\s+(?:node|entry|observation|record|finding|item|target)\b", re.I),
  re.compile(r"\b(?:for|about|of|on)\s+(?:it|them)\s*[?.,!]*$", re.I),
)

def resolve(question:str, authenticated_selection=None):
    """No verified selection is available to F1.15. Reject forged UI selection context."""
    if authenticated_selection is not None:
        raise ValueError('F115_D0_VERIFIED_SELECTION_CONTEXT_UNAVAILABLE')
    if not isinstance(question,str) or len(question)>1000:
        raise ValueError('F115_GATE_QUESTION_INVALID')
    has_referent=any(p.search(question) for p in UNRESOLVED)
    ids=sorted(set(EXPLICIT_ID.findall(question)))
    if not has_referent:
        return {'decision':'PASS','reason':'NO_UNRESOLVED_REFERENT_MATCH','explicitIds':ids,'selectionContext':'NONE_VERIFIED'}
    if len(ids)==1:
        return {'decision':'PASS','reason':'EXPLICIT_ID_SYNTAX_ONLY_NOT_GRAPH_VERIFIED','explicitIds':ids,'selectionContext':'NONE_VERIFIED'}
    return {'decision':'CLARIFY','reason':'UNRESOLVED_REFERENT_NO_VERIFIED_SELECTION' if not ids else 'MULTIPLE_REFERENT_IDS_NEED_RESOLUTION','explicitIds':ids,'selectionContext':'NONE_VERIFIED'}
