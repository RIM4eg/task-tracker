CREATE TABLE projects
(
    id UUID PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    description VARCHAR(2000),
    CONSTRAINT ck_projects_name_not_blank CHECK (btrim(name) <> '')
);

CREATE INDEX ix_projects_name ON projects (name);
