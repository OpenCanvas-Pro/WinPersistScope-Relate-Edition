MATCH p=(a:AdversarialNode {id: 'ADV-CYCLE-A'})-[:ADV_CYCLE*1..3]->(b:AdversarialNode) RETURN b.id AS end_id, length(p) AS hops ORDER BY hops, end_id LIMIT 8
