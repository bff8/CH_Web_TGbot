CREATE TABLE IF NOT EXISTS users (
    id serial PRIMARY KEY,
    telegram_id bigint NOT NULL UNIQUE,
    name text
);

CREATE TABLE IF NOT EXISTS questions (
    id serial PRIMARY KEY,
    test_name text NOT NULL,
    text text NOT NULL,
    option1 text NOT NULL,
    option2 text NOT NULL,
    option3 text NOT NULL,
    option4 text NOT NULL,
    correct_option int NOT NULL
);

CREATE TABLE IF NOT EXISTS results (
    id serial PRIMARY KEY,
    user_id int NOT NULL REFERENCES users(id),
    test_name text NOT NULL,
    correct_count int NOT NULL,
    total_count int NOT NULL,
    created_at timestamp NOT NULL DEFAULT now()
);
