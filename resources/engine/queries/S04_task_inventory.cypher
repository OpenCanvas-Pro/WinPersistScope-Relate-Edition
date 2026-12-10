MATCH (t:ScheduledTaskDefinition {id: 'TASK-0000'}) RETURN t.id AS task_id, t.evaluation_status AS evaluation_status, t.collection_state AS collection_state, t.source_pointer AS task_pointer LIMIT 8
