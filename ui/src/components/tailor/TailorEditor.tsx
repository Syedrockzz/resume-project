import { useEffect, useState } from 'react';
import { Download, Plus, Sparkles, Loader2 } from 'lucide-react';
import { apiClient } from '../../api/client';
import { useAddProject, useTailorResume } from '../../hooks/useQueries';
import type { TailoredResumeResponse } from '../../types/api';

interface TailorEditorProps {
  resumeId: string;
  initialTitle?: string;
  initialDescription?: string;
}

const stripCitations = (text: string) =>
  text
    .replace(/\[(?:\d+(?:-\d+)?(?:\s*,\s*\d+(?:-\d+)?)*)\]/g, '')
    .replace(/\s+([,.])/g, '$1')
    .replace(/\s{2,}/g, ' ')
    .trim();

export function TailorEditor({ resumeId, initialTitle = '', initialDescription = '' }: TailorEditorProps) {
  const [targetTitle, setTargetTitle] = useState(initialTitle);
  const [jobDescription, setJobDescription] = useState(initialDescription);
  const [result, setResult] = useState<TailoredResumeResponse | null>(null);
  const [exportError, setExportError] = useState<string | null>(null);
  const [templateId, setTemplateId] = useState<'classic-ats' | 'projects-first'>('classic-ats');

  // Project adder state (Phase 2 step 1)
  const [projectName, setProjectName] = useState('');
  const [projectStack, setProjectStack] = useState('');
  const [projectDesc, setProjectDesc] = useState('');
  const [projectAdded, setProjectAdded] = useState(false);

  const addProjectMutation = useAddProject(resumeId);
  const tailorMutation = useTailorResume();

  useEffect(() => {
    if (initialTitle) setTargetTitle(initialTitle);
    if (initialDescription) setJobDescription(initialDescription);
  }, [initialTitle, initialDescription]);

  const handleAddProject = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!projectName.trim() || !projectDesc.trim()) return;
    await addProjectMutation.mutateAsync({
      name: projectName,
      techStack: projectStack,
      description: projectDesc,
    });
    setProjectName('');
    setProjectStack('');
    setProjectDesc('');
    setProjectAdded(true);
    setTimeout(() => setProjectAdded(false), 2500);
  };

  const handleGenerate = async () => {
    if (!jobDescription.trim()) return;
    const generated = await tailorMutation.mutateAsync({
      resumeId,
      targetTitle: targetTitle.trim() || undefined,
      jobDescription,
      templateId,
    });
    generated.document = { ...generated.document, templateId };
    setResult(generated);
  };

  const handleUpdateBullet = (sectionIndex: number, bulletIndex: number, newText: string) => {
    if (!result) return;
    const nextSections = result.sections.map((sec, sIdx) =>
      sIdx !== sectionIndex
        ? sec
        : {
            ...sec,
            bullets: sec.bullets.map((b, bIdx) => (bIdx === bulletIndex ? { ...b, text: newText } : b)),
          }
    );
    setResult({ ...result, sections: nextSections });
  };

  const handleDownloadPdf = async () => {
    if (!result) return;
    setExportError(null);
    try {
      const blob = await apiClient.exportTailoredPdf(result);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `tailored-resume-${result.targetTitle.toLowerCase().replace(/[^a-z0-9]+/g, '-')}.pdf`;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      setExportError(err instanceof Error ? err.message : 'PDF export failed.');
    }
  };

  return (
    <div className="grid h-full grid-cols-1 gap-4 lg:grid-cols-12">
      {/* Left column: Job description & optional project addition */}
      <div className="flex flex-col gap-4 overflow-y-auto lg:col-span-5">
        <div className="rounded-xl border border-slate-800 bg-slate-950/90 p-4">
          <h2 className="text-sm font-semibold text-white">1. Target Job Description</h2>
          <div className="mt-3 space-y-3">
            <div>
              <label htmlFor="tailor-title" className="text-xs text-slate-400">
                Target Role Title
              </label>
              <input
                id="tailor-title"
                type="text"
                value={targetTitle}
                onChange={(e) => setTargetTitle(e.target.value)}
                placeholder="e.g., Full Stack Developer (React + .NET)"
                className="mt-1 w-full rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-sm text-white placeholder:text-slate-500 focus:border-sky-400 focus:outline-none"
              />
            </div>

            <div>
              <label htmlFor="tailor-template" className="text-xs text-slate-400">
                Resume Template
              </label>
              <select
                id="tailor-template"
                value={templateId}
                onChange={(e) => {
                  const nextTemplate = e.target.value as 'classic-ats' | 'projects-first';
                  setTemplateId(nextTemplate);
                  if (result) setResult({ ...result, document: { ...result.document, templateId: nextTemplate } });
                }}
                className="mt-1 w-full rounded-lg border border-slate-700 bg-slate-900 px-3 py-2 text-sm text-white focus:border-sky-400 focus:outline-none"
              >
                <option value="classic-ats">Classic ATS (recommended)</option>
                <option value="projects-first">Projects First (student or fresher)</option>
              </select>
            </div>

            <div>
              <label htmlFor="tailor-jd" className="text-xs text-slate-400">
                Job Description
              </label>
              <textarea
                id="tailor-jd"
                rows={7}
                value={jobDescription}
                onChange={(e) => setJobDescription(e.target.value)}
                placeholder="Paste the job description here..."
                className="mt-1 w-full rounded-lg border border-slate-700 bg-slate-900 p-3 text-sm text-white placeholder:text-slate-500 focus:border-sky-400 focus:outline-none"
              />
            </div>

            <button
              type="button"
              disabled={!jobDescription.trim() || tailorMutation.isPending}
              onClick={() => void handleGenerate()}
              className="flex w-full items-center justify-center gap-2 rounded-lg bg-sky-500 px-4 py-2.5 text-sm font-semibold text-slate-950 transition hover:bg-sky-400 disabled:cursor-not-allowed disabled:opacity-50"
            >
              {tailorMutation.isPending ? (
                <>
                  <Loader2 className="h-4 w-4 animate-spin" /> Generating grounded bullets...
                </>
              ) : (
                <>
                  <Sparkles className="h-4 w-4" /> Generate Tailored Resume
                </>
              )}
            </button>
            {tailorMutation.isError && (
              <p className="text-xs text-rose-400">
                {tailorMutation.error instanceof Error ? tailorMutation.error.message : 'Generation failed.'}
              </p>
            )}
          </div>
        </div>

        <form
          onSubmit={(e) => void handleAddProject(e)}
          className="rounded-xl border border-slate-800 bg-slate-950/90 p-4"
        >
          <h2 className="text-sm font-semibold text-white">Add Project Context (Optional)</h2>
          <p className="mt-0.5 text-xs text-slate-400">
            Embed additional project details into your RAG index for richer tailored bullets.
          </p>
          <div className="mt-3 space-y-2.5">
            <input
              type="text"
              value={projectName}
              onChange={(e) => setProjectName(e.target.value)}
              placeholder="Project name"
              className="w-full rounded-lg border border-slate-700 bg-slate-900 px-3 py-1.5 text-xs text-white placeholder:text-slate-500 focus:border-sky-400 focus:outline-none"
            />
            <input
              type="text"
              value={projectStack}
              onChange={(e) => setProjectStack(e.target.value)}
              placeholder="Tech stack (e.g., C#, .NET 8, pgvector, React)"
              className="w-full rounded-lg border border-slate-700 bg-slate-900 px-3 py-1.5 text-xs text-white placeholder:text-slate-500 focus:border-sky-400 focus:outline-none"
            />
            <textarea
              rows={3}
              value={projectDesc}
              onChange={(e) => setProjectDesc(e.target.value)}
              placeholder="What you built and achieved..."
              className="w-full rounded-lg border border-slate-700 bg-slate-900 p-2.5 text-xs text-white placeholder:text-slate-500 focus:border-sky-400 focus:outline-none"
            />
            <button
              type="submit"
              disabled={!projectName.trim() || !projectDesc.trim() || addProjectMutation.isPending}
              className="inline-flex items-center gap-1.5 rounded-lg border border-slate-700 bg-slate-900 px-3 py-1.5 text-xs font-medium text-slate-200 hover:border-sky-400 disabled:opacity-50"
            >
              <Plus className="h-3.5 w-3.5" />
              {addProjectMutation.isPending ? 'Embedding...' : 'Embed Project'}
            </button>
            {projectAdded && <span className="ml-2 text-xs text-emerald-400">Project embedded!</span>}
          </div>
        </form>
      </div>

      {/* Right column: Editable bullets & verifiable sources */}
      <div className="flex flex-col overflow-hidden rounded-xl border border-slate-800 bg-slate-950/90 lg:col-span-7">
        <div className="flex items-center justify-between border-b border-slate-800 p-4">
          <div>
            <h2 className="text-sm font-semibold text-white">2. Editable Tailored Resume</h2>
            <p className="text-xs text-slate-400">Every bullet includes [n] source citations so you can verify facts.</p>
          </div>
          {result && (
            <button
              type="button"
              onClick={() => void handleDownloadPdf()}
              className="inline-flex items-center gap-1.5 rounded-lg bg-emerald-500 px-3 py-1.5 text-xs font-semibold text-slate-950 hover:bg-emerald-400"
            >
              <Download className="h-3.5 w-3.5" /> Export PDF
            </button>
          )}
        </div>

        {exportError && <div className="bg-rose-950/60 px-4 py-2 text-xs text-rose-200">{exportError}</div>}

        {!result ? (
          <div className="flex flex-1 items-center justify-center p-8 text-center text-sm text-slate-400">
            Paste a job description and click <strong className="mx-1 text-slate-200">Generate Tailored Resume</strong> to
            build grounded bullets.
          </div>
        ) : (
          <div className="flex-1 space-y-5 overflow-y-auto p-4">
            <div className="mx-auto max-w-[620px] rounded-sm bg-white p-6 text-slate-900 shadow-xl">
              <div className="border-b border-slate-300 pb-3 text-center">
                <div className="text-xl font-bold">{result.document.header.name || result.targetTitle}</div>
                {result.document.header.city && (
                  <div className="mt-1 text-xs text-slate-600">{result.document.header.city}</div>
                )}
              </div>

              {stripCitations(result.summary) && (
                <section className="mt-4">
                  <h3 className="text-xs font-bold uppercase tracking-wide">Summary</h3>
                  <p className="mt-1 text-xs leading-relaxed">{stripCitations(result.summary)}</p>
                </section>
              )}

              {result.document.templateId === 'projects-first'
                ? result.document.projects.map((project) => (
                    <section key={`${project.title}-${project.organization}`} className="mt-4">
                      <h3 className="text-xs font-bold">{project.title}</h3>
                      {project.details.map((detail, index) => (
                        <p key={index} className="mt-1 text-xs leading-relaxed">• {stripCitations(detail)}</p>
                      ))}
                    </section>
                  ))
                : result.document.experience.map((entry) => (
                    <section key={`${entry.title}-${entry.organization}`} className="mt-4">
                      <h3 className="text-xs font-bold">
                        {entry.title}{entry.organization ? ` — ${entry.organization}` : ''}
                      </h3>
                    </section>
                  ))}

              {result.document.skills.length > 0 && (
                <section className="mt-4">
                  <h3 className="text-xs font-bold uppercase tracking-wide">Skills</h3>
                  <p className="mt-1 text-xs">{result.document.skills.join(' • ')}</p>
                </section>
              )}

              {result.document.education.map((entry) => (
                <section key={`${entry.degree}-${entry.institution}`} className="mt-4">
                  <h3 className="text-xs font-bold uppercase tracking-wide">Education</h3>
                  <p className="mt-1 text-xs">
                    {entry.degree}{entry.institution ? ` — ${entry.institution}` : ''}{entry.dates ? ` | ${entry.dates}` : ''}
                  </p>
                </section>
              ))}
            </div>

            <div>
              <label className="text-xs font-semibold uppercase tracking-wider text-sky-400">Summary</label>
              <textarea
                rows={3}
                value={result.summary}
                onChange={(e) => setResult({ ...result, summary: e.target.value })}
                className="mt-1.5 w-full rounded-lg border border-slate-800 bg-slate-900 p-2.5 text-sm text-slate-100 focus:border-sky-400 focus:outline-none"
              />
            </div>

            {result.sections.map((section, sIdx) => (
              <div key={`${section.title}-${sIdx}`} className="space-y-2">
                <h3 className="text-xs font-semibold uppercase tracking-wider text-sky-400">{section.title}</h3>
                {section.bullets.map((bullet, bIdx) => (
                  <textarea
                    key={bIdx}
                    rows={2}
                    value={bullet.text}
                    onChange={(e) => handleUpdateBullet(sIdx, bIdx, e.target.value)}
                    className="w-full rounded-lg border border-slate-800 bg-slate-900 p-2.5 text-xs leading-relaxed text-slate-200 focus:border-sky-400 focus:outline-none"
                  />
                ))}
              </div>
            ))}

            <div className="border-t border-slate-800 pt-4">
              <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                Retrieved Source Excerpts ({result.sources.length})
              </h3>
              <div className="mt-2 space-y-2">
                {result.sources.map((src) => (
                  <div key={src.chunkId} className="rounded-lg border border-slate-800 bg-slate-900/60 p-2.5 text-xs">
                    <span className="mr-2 font-mono font-bold text-sky-300">[{src.citation}]</span>
                    <span className="mr-2 uppercase text-slate-400">{src.section}</span>
                    <p className="mt-1 text-slate-300">{src.text}</p>
                  </div>
                ))}
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
