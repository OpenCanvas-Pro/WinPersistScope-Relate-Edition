MATCH (h:AdversarialNode {id: 'ADV-HUB'})-[:ADV_FANOUT]->(n:AdversarialNode) RETURN n.id AS leaf_id ORDER BY leaf_id LIMIT 8
