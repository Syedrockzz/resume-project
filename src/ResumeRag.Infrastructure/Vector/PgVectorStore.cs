using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;
using ResumeRag.Core.Interfaces;
using ResumeRag.Core.Models;
using ResumeRag.Infrastructure.Options;

namespace ResumeRag.Infrastructure.Vector;

public sealed class PgVectorStore : IVectorStore, IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly int _vectorDimensions;

    public PgVectorStore(IOptions<DatabaseOptions> dbOptions, IOptions<OllamaOptions> ollamaOptions)
    {
        _dataSource = NpgsqlDataSource.Create(dbOptions.Value.Postgres);
        _vectorDimensions = ollamaOptions.Value.VectorDimensions;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);

        var sql = $"""
            CREATE EXTENSION IF NOT EXISTS vector;

            CREATE TABLE IF NOT EXISTS jobs (
                job_id           TEXT PRIMARY KEY,
                title            TEXT NOT NULL,
                company          TEXT,
                location         TEXT,
                skills           TEXT,
                description      TEXT,
                experience_level TEXT,
                embedding        vector({_vectorDimensions})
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
                embedding   vector({_vectorDimensions})
            );

            CREATE INDEX IF NOT EXISTS idx_resume_chunks_resume_id ON resume_chunks (resume_id);
            CREATE INDEX IF NOT EXISTS idx_jobs_embedding_hnsw ON jobs USING hnsw (embedding vector_cosine_ops);
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task UpsertJobsAsync(IEnumerable<Job> jobs, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string sql = """
            INSERT INTO jobs (job_id, title, company, location, skills, description, experience_level, embedding)
            VALUES (@job_id, @title, @company, @location, @skills, @description, @experience_level, @embedding::vector)
            ON CONFLICT (job_id) DO UPDATE SET
                title = EXCLUDED.title,
                company = EXCLUDED.company,
                location = EXCLUDED.location,
                skills = EXCLUDED.skills,
                description = EXCLUDED.description,
                experience_level = EXCLUDED.experience_level,
                embedding = EXCLUDED.embedding;
            """;

        foreach (var job in jobs)
        {
            if (job.Embedding is null || job.Embedding.Length == 0)
            {
                throw new InvalidOperationException($"Job '{job.JobId}' is missing an embedding.");
            }

            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("job_id", job.JobId);
            cmd.Parameters.AddWithValue("title", job.Title);
            cmd.Parameters.AddWithValue("company", job.Company);
            cmd.Parameters.AddWithValue("location", job.Location);
            cmd.Parameters.AddWithValue("skills", job.Skills);
            cmd.Parameters.AddWithValue("description", job.Description);
            cmd.Parameters.AddWithValue("experience_level", job.ExperienceLevel);
            cmd.Parameters.AddWithValue("embedding", FormatVector(job.Embedding));
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task<int> GetJobCountAsync(CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM jobs;", conn);
        var count = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(count, CultureInfo.InvariantCulture);
    }

    public async Task<IReadOnlyList<Job>> GetAllJobsAsync(CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        const string sql = """
            SELECT job_id, title, company, location, skills, description, experience_level
            FROM jobs
            ORDER BY job_id;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var results = new List<Job>();
        while (await reader.ReadAsync(ct))
        {
            results.Add(ReadJob(reader));
        }
        return results;
    }

    public async Task SaveResumeAsync(Resume resume, IEnumerable<ResumeChunk> chunks, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string insertResumeSql = """
            INSERT INTO resumes (resume_id, file_name, created_at)
            VALUES (@resume_id, @file_name, @created_at);
            """;

        await using (var resumeCmd = new NpgsqlCommand(insertResumeSql, conn, tx))
        {
            resumeCmd.Parameters.AddWithValue("resume_id", resume.ResumeId);
            resumeCmd.Parameters.AddWithValue("file_name", resume.FileName);
            resumeCmd.Parameters.AddWithValue("created_at", resume.CreatedAt.UtcDateTime);
            await resumeCmd.ExecuteNonQueryAsync(ct);
        }

        await InsertChunksInternalAsync(conn, tx, resume.ResumeId, chunks, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<Resume?> GetResumeAsync(Guid resumeId, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        const string sql = "SELECT resume_id, file_name, created_at FROM resumes WHERE resume_id = @resume_id;";
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("resume_id", resumeId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return null;
        }

        return new Resume
        {
            ResumeId = reader.GetGuid(0),
            FileName = reader.GetString(1),
            CreatedAt = reader.GetFieldValue<DateTimeOffset>(2)
        };
    }

    public async Task<IReadOnlyList<ResumeChunk>> GetResumeChunksAsync(Guid resumeId, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        const string sql = """
            SELECT chunk_id, resume_id, section, chunk_index, content, embedding::text
            FROM resume_chunks
            WHERE resume_id = @resume_id
            ORDER BY chunk_index;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("resume_id", resumeId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var chunks = new List<ResumeChunk>();
        while (await reader.ReadAsync(ct))
        {
            var embeddingText = reader.IsDBNull(5) ? null : reader.GetString(5);
            chunks.Add(new ResumeChunk
            {
                ChunkId = reader.GetGuid(0),
                ResumeId = reader.GetGuid(1),
                Section = reader.GetString(2),
                ChunkIndex = reader.GetInt32(3),
                Content = reader.GetString(4),
                Embedding = embeddingText is null ? null : ParseVector(embeddingText)
            });
        }

        return chunks;
    }

    public async Task<bool> UpdateChunkSectionAsync(Guid resumeId, Guid chunkId, string section, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        const string sql = """
            UPDATE resume_chunks
            SET section = @section
            WHERE resume_id = @resume_id AND chunk_id = @chunk_id;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("section", section.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("resume_id", resumeId);
        cmd.Parameters.AddWithValue("chunk_id", chunkId);

        var rows = await cmd.ExecuteNonQueryAsync(ct);
        return rows > 0;
    }

    public async Task AddChunksAsync(Guid resumeId, IEnumerable<ResumeChunk> chunks, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await InsertChunksInternalAsync(conn, tx, resumeId, chunks, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<bool> DeleteResumeAsync(Guid resumeId, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        const string sql = "DELETE FROM resumes WHERE resume_id = @resume_id;";
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("resume_id", resumeId);
        var rows = await cmd.ExecuteNonQueryAsync(ct);
        return rows > 0;
    }

    public async Task<IReadOnlyList<(Job Job, double Similarity)>> FindNearestJobsAsync(
        float[] queryEmbedding,
        int limit,
        string? location = null,
        string? experienceLevel = null,
        CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);

        const string sql = """
            SELECT job_id, title, company, location, skills, description, experience_level,
                   1 - (embedding <=> @query::vector) AS similarity
            FROM jobs
            WHERE embedding IS NOT NULL
              AND (@location IS NULL OR location ILIKE '%' || @location || '%')
              AND (@experience_level IS NULL OR experience_level ILIKE '%' || @experience_level || '%')
            ORDER BY embedding <=> @query::vector
            LIMIT @limit;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("query", FormatVector(queryEmbedding));
        cmd.Parameters.Add("location", NpgsqlDbType.Text).Value =
            string.IsNullOrWhiteSpace(location) ? DBNull.Value : location.Trim();
        cmd.Parameters.Add("experience_level", NpgsqlDbType.Text).Value =
            string.IsNullOrWhiteSpace(experienceLevel) ? DBNull.Value : experienceLevel.Trim();
        cmd.Parameters.AddWithValue("limit", limit);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var results = new List<(Job, double)>();
        while (await reader.ReadAsync(ct))
        {
            var job = ReadJob(reader);
            var similarity = reader.IsDBNull(7) ? 0.0 : reader.GetDouble(7);
            results.Add((job, Math.Clamp(similarity, 0.0, 1.0)));
        }

        return results;
    }

    public async Task<IReadOnlyList<MatchEvidence>> FindRelevantChunksAsync(
        Guid resumeId,
        float[] queryEmbedding,
        int limit,
        CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);

        const string sql = """
            SELECT chunk_id, section, content,
                   1 - (embedding <=> @query::vector) AS similarity
            FROM resume_chunks
            WHERE resume_id = @resume_id
              AND embedding IS NOT NULL
            ORDER BY embedding <=> @query::vector
            LIMIT @limit;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("resume_id", resumeId);
        cmd.Parameters.AddWithValue("query", FormatVector(queryEmbedding));
        cmd.Parameters.AddWithValue("limit", limit);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var results = new List<MatchEvidence>();
        var citation = 1;
        while (await reader.ReadAsync(ct))
        {
            var similarity = reader.IsDBNull(3) ? 0.0 : reader.GetDouble(3);
            results.Add(new MatchEvidence
            {
                Citation = citation++,
                ChunkId = reader.GetGuid(0),
                Section = reader.GetString(1),
                Text = reader.GetString(2),
                Similarity = Math.Round(Math.Clamp(similarity, 0.0, 1.0), 4)
            });
        }

        return results;
    }

    private static async Task InsertChunksInternalAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        Guid resumeId,
        IEnumerable<ResumeChunk> chunks,
        CancellationToken ct)
    {
        const string insertChunkSql = """
            INSERT INTO resume_chunks (chunk_id, resume_id, section, chunk_index, content, embedding)
            VALUES (@chunk_id, @resume_id, @section, @chunk_index, @content, @embedding::vector);
            """;

        foreach (var chunk in chunks)
        {
            if (chunk.Embedding is null || chunk.Embedding.Length == 0)
            {
                throw new InvalidOperationException($"Resume chunk '{chunk.ChunkId}' is missing an embedding.");
            }

            await using var chunkCmd = new NpgsqlCommand(insertChunkSql, conn, tx);
            chunkCmd.Parameters.AddWithValue("chunk_id", chunk.ChunkId);
            chunkCmd.Parameters.AddWithValue("resume_id", resumeId);
            chunkCmd.Parameters.AddWithValue("section", chunk.Section);
            chunkCmd.Parameters.AddWithValue("chunk_index", chunk.ChunkIndex);
            chunkCmd.Parameters.AddWithValue("content", chunk.Content);
            chunkCmd.Parameters.AddWithValue("embedding", FormatVector(chunk.Embedding));
            await chunkCmd.ExecuteNonQueryAsync(ct);
        }
    }

    private static Job ReadJob(NpgsqlDataReader reader) => new()
    {
        JobId = reader.GetString(0),
        Title = reader.GetString(1),
        Company = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
        Location = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
        Skills = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
        Description = reader.IsDBNull(5) ? string.Empty : reader.GetString(5),
        ExperienceLevel = reader.IsDBNull(6) ? string.Empty : reader.GetString(6)
    };

    private static string FormatVector(float[] vector)
    {
        var sb = new StringBuilder(vector.Length * 10);
        sb.Append('[');
        for (var i = 0; i < vector.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(vector[i].ToString("G9", CultureInfo.InvariantCulture));
        }
        sb.Append(']');
        return sb.ToString();
    }

    private static float[] ParseVector(string text)
    {
        var trimmed = text.Trim('[', ']');
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return Array.Empty<float>();
        }

        var parts = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var values = new float[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            values[i] = float.Parse(parts[i], CultureInfo.InvariantCulture);
        }
        return values;
    }

    public ValueTask DisposeAsync() => _dataSource.DisposeAsync();
}
