CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE IF NOT EXISTS jobs (
    job_id           TEXT PRIMARY KEY,
    title            TEXT NOT NULL,
    company          TEXT,
    location         TEXT,
    skills           TEXT,
    description      TEXT,
    experience_level TEXT,
    embedding        vector(768)
);

CREATE TABLE IF NOT EXISTS resumes (
    resume_id   UUID PRIMARY KEY,
    file_name   TEXT NOT NULL,
    created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS resume_chunks (
    chunk_id    UUID PRIMARY KEY,
    resume_id   UUID NOT NULL REFERENCES resumes(resume_id) ON DELETE CASCADE,
    section     TEXT NOT NULL,
    chunk_index INT NOT NULL DEFAULT 0,
    content     TEXT NOT NULL,
    embedding   vector(768)
);

CREATE INDEX IF NOT EXISTS idx_resume_chunks_resume_id ON resume_chunks (resume_id);
CREATE INDEX IF NOT EXISTS idx_jobs_embedding_hnsw ON jobs USING hnsw (embedding vector_cosine_ops);
