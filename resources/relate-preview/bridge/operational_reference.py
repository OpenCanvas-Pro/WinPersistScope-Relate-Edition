"""Candidate 015 reference contract: canonical admitted G02 versus staged G02.

original_sha256 fields describe the canonical distribution database in this
contract, not the historical LAB002 database. Both files are read and hashed.
"""
import hashlib
from pathlib import Path

CONTRACT = 'wps.canonical-dataset-reference/1'

def bind_reference(reader, reference, expected):
    reference = Path(reference).resolve(strict=True)
    if reference == Path(reader.DB).resolve(strict=True):
        raise ValueError('REFERENCE_EQUALS_WORKING_DATABASE')
    if hashlib.sha256(reference.read_bytes()).hexdigest() != expected:
        raise ValueError('CANONICAL_REFERENCE_HASH_MISMATCH')
    if hashlib.sha256(Path(reader.DB).read_bytes()).hexdigest() != expected:
        raise ValueError('WORKING_DATABASE_HASH_MISMATCH')
    reader.ORIGINAL_DB = reference
    reader.ORIGINAL_DB_SHA = expected
