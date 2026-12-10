CREATE TABLE attachments
(
    id UUID PRIMARY KEY,
    task_id UUID NOT NULL,
    file_name VARCHAR(255) NOT NULL,
    content_type VARCHAR(255) NOT NULL,
    size_bytes BIGINT NOT NULL,
    is_uploaded BOOLEAN NOT NULL,
    CONSTRAINT fk_attachments_tasks FOREIGN KEY (task_id) REFERENCES tasks (id) ON DELETE CASCADE,
    CONSTRAINT ck_attachments_file_name_not_blank CHECK (btrim(file_name) <> ''),
    CONSTRAINT ck_attachments_size_bytes_positive CHECK (size_bytes > 0)
);

CREATE INDEX ix_attachments_task_id_id ON attachments (task_id, id);
