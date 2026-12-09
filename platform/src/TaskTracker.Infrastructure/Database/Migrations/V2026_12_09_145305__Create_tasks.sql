CREATE TABLE tasks
(
    id UUID PRIMARY KEY,
    project_id UUID NOT NULL,
    title VARCHAR(200) NOT NULL,
    description VARCHAR(4000),
    status VARCHAR(20) NOT NULL,
    assignee_id UUID,
    deadline DATE,
    CONSTRAINT fk_tasks_projects FOREIGN KEY (project_id) REFERENCES projects (id) ON DELETE CASCADE,
    -- The assignee must work in the task's project; removing the membership unassigns the task.
    CONSTRAINT fk_tasks_project_members FOREIGN KEY (project_id, assignee_id)
        REFERENCES project_members (project_id, user_id) ON DELETE SET NULL (assignee_id),
    CONSTRAINT ck_tasks_title_not_blank CHECK (btrim(title) <> ''),
    CONSTRAINT ck_tasks_status CHECK (status IN ('Todo', 'InProgress', 'Done'))
);

CREATE INDEX ix_tasks_project_id_assignee_id ON tasks (project_id, assignee_id);
