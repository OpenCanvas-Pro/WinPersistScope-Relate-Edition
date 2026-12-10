MATCH (e:CollectionError {id: 'ERR-0000'}) RETURN e.id AS error_id, e.category AS category, e.source_pointer AS error_pointer LIMIT 8
