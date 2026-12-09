CREATE TABLE users
(
    id UUID PRIMARY KEY,
    display_name VARCHAR(120) NOT NULL,
    email VARCHAR(320) NOT NULL,
    created_at_utc TIMESTAMPTZ NOT NULL
);

CREATE UNIQUE INDEX ix_users_email ON users (email);
