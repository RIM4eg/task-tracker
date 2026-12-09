CREATE TABLE comments
(
    id UUID PRIMARY KEY,
    task_id UUID NOT NULL,
    author_id UUID NOT NULL,
    body VARCHAR(4000) NOT NULL,
    CONSTRAINT fk_comments_tasks FOREIGN KEY (task_id) REFERENCES tasks (id) ON DELETE CASCADE,
    CONSTRAINT fk_comments_users FOREIGN KEY (author_id) REFERENCES users (id),
    CONSTRAINT ck_comments_body_not_blank CHECK (btrim(body) <> '')
);

CREATE INDEX ix_comments_task_id_id ON comments (task_id, id);
