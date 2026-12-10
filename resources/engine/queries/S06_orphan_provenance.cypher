MATCH (n:AdversarialNode {id: 'ADV-ORPHAN'}) OPTIONAL MATCH (n)-[r]->(m) RETURN n.id AS node_id, n.source_pointer AS source_pointer, count(r) AS outgoing LIMIT 8
