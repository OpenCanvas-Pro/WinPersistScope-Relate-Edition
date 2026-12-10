MATCH (e:PersistenceEntry {id: 'E-0002'})-[:HAS_REASON]->(r:ReviewReason) RETURN e.id AS entry_id, r.text AS reason, r.origin AS origin, r.source_pointer AS reason_pointer LIMIT 8
