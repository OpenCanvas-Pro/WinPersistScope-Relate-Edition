MATCH (c:AdversarialCheck) RETURN c.id AS check_id, c.check_name AS check_name, c.status AS status, c.source_pointer AS pointer ORDER BY check_id LIMIT 8
