# ResumeRag

A local RAG (Retrieval-Augmented Generation) job matching and resume tailoring application built with a **C# / .NET 8** backend, **PostgreSQL + pgvector**, **Ollama**, and a **React + TypeScript + Three.js** 3D interface.

> **Sample Data Note:** `data/jobs.csv` contains 60 synthetic job postings with fictional company names for local testing and evaluation.
> **Credit:** Inspired by the open-source [Resume Matcher](https://github.com/srbhr/Resume-Matcher) project.

---

## Architecture

```
            +-------------------+
 Resume --> | Parser (PDF/DOCX) |--> text --> SectionChunker --> Ollama Embeddings --+
            +-------------------+                                                    |
                                                                                     v
 jobs.csv --> JobCsvLoader --> job text --> Ollama Embeddings ------------------> pgvector
                                                                                     |
 "Match" request --> query by resume chunk vectors --> top jobs <--------------------+
                          |
                          v
        Retrieved resume chunks + job description --> Ollama LLM --> explanation + gaps + [n] citations
                          |
                          v
          React + TypeScript UI (3D Match Galaxy + 2D List fallback) <-- REST/JSON
```

The LLM never sees the entire database—only the target job description and the top retrieved resume chunks, keeping explanations and tailored resume bullets grounded with verifiable `[n]` citations.

---

## Repository Structure

```
├── ResumeRag.sln
├── docker-compose.yml               # PostgreSQL 16 + pgvector
├── db/init.sql                      # Schema initialization
├── data/jobs.csv                    # 60 synthetic job postings
├── eval/                            # Step 14 retrieval evaluation harness (8 test resumes)
├── src/
│   ├── ResumeRag.Core/              # Domain models & interfaces (zero external dependencies)
│   ├── ResumeRag.Infrastructure/    # PdfPig, OpenXML, SectionChunker, Ollama, pgvector, QuestPDF
│   └── ResumeRag.Api/               # ASP.NET Core 8 Web API + Swagger + CORS
├── tests/ResumeRag.Tests/           # xUnit unit tests
└── ui/                              # Vite + React + TypeScript + Three.js (@react-three/fiber)
```

---

## Prerequisites & Setup

1. **Install tools:**
   - [.NET 8 SDK](https://dotnet.microsoft.com/download)
   - [Docker Desktop](https://www.docker.com/products/docker-desktop/)
   - [Ollama](https://ollama.com/)
   - [Node.js 20+](https://nodejs.org/)

2. **Pull local Ollama models:**
   ```bash
   ollama pull nomic-embed-text
   ollama pull llama3.1:8b
   ```

3. **Start PostgreSQL with pgvector:**
   ```bash
   docker compose up -d
   ```

4. **Run the .NET backend API:**
   ```bash
   dotnet restore
   dotnet test
   dotnet run --project src/ResumeRag.Api --urls http://localhost:5000
   ```
   Swagger UI is available at `http://localhost:5000/swagger`.

5. **Run the React + Three.js frontend:**
   ```bash
   cd ui
   npm install
   npm run dev
   ```
   Open `http://localhost:5173`. On startup, the API automatically embeds and seeds all 60 sample jobs from `data/jobs.csv` into pgvector, so you can immediately upload a PDF/DOCX resume or build one from scratch using the **I don't have one yet** form.

---

## API Endpoints

| Method | Route | Purpose |
|---|---|---|
| `GET` | `/health` | Check DB readiness, job count, and configured Ollama models |
| `POST` | `/jobs/import` | Load and embed `data/jobs.csv` (idempotent upsert) |
| `GET` | `/jobs` | List imported jobs |
| `POST` | `/resume` | Upload PDF/DOCX/TXT resume, chunk sections, embed, and store |
| `GET` | `/resume/{id}/chunks` | List detected resume sections and chunk text |
| `PATCH` | `/resume/{id}/chunks/{chunkId}` | Reassign a chunk's section label |
| `POST` | `/resume/{id}/projects` | Embed additional project descriptions (`section = "projects"`) |
| `DELETE` | `/resume/{id}` | Delete a resume and all its chunks |
| `GET` | `/jobs/match?resumeId=&top=` | Rank top matching jobs with grounded explanations, gaps, and `[n]` citations |
| `POST` | `/resume/tailor` | Generate grounded, editable tailored resume bullets with source citations |
| `POST` | `/resume/tailor/pdf` | Export a tailored resume to PDF (QuestPDF) |

---

## UI Features ("Match Galaxy")

- **Upload screen:** Drag-and-drop PDF/DOCX uploader with progress bar, validation, and one-click `jobs.csv` import.
- **Sections screen:** 3D orbiting chunk nodes paired with a 2D inspector to read and fix wrongly split sections.
- **Match Galaxy (3D):** Resume sits at the center core; top 10 job cards orbit at distances inversely proportional to match score, connected to matching resume sections. Hovering `[n]` citations in the 2D detail panel highlights the corresponding 3D resume section node and link.
- **Accessibility & Fallbacks:** Includes a **List View** toggle (default on narrow screens), full keyboard navigation, and `prefers-reduced-motion` support.
- **Tailor screen (Phase 2):** Add extra project context, paste or prefill a job description, generate grounded bullets, edit them inline, and export a PDF.

---

## Retrieval Evaluation (Step 14)

With the API running and `jobs.csv` imported, run the evaluation harness against 8 labeled test resumes:

```bash
python3 eval/evaluate.py http://localhost:5000
```

It reports **Hit Rate @ 5** and **Mean Recall @ 5** across all test profiles so you can benchmark embedding models or scoring weights.
