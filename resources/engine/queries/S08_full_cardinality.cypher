MATCH (h:AdversarialNode {id: 'ADV-HUB'})-[:ADV_FANOUT]->(n:AdversarialNode) RETURN count(n) AS full_count LIMIT 8
