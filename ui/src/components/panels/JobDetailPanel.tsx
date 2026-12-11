import { Sparkles, X, MapPin, Building2, Briefcase } from 'lucide-react';
import type { JobMatch } from '../../types/api';
import { getScoreColor } from '../scene/layout';
import { CitationList } from './CitationList';
import { GapList } from './GapList';

interface JobDetailPanelProps {
  job: JobMatch | null;
  onClose: () => void;
  onHoverCitation: (chunkId: string | null, section: string | null) => void;
  onTailorJob: (title: string, description: string) => void;
}

export function JobDetailPanel({
  job,
  onClose,
  onHoverCitation,
  onTailorJob,
}: JobDetailPanelProps) {
  if (!job) {
    return (
      <aside className="flex h-full flex-col items-center justify-center rounded-xl border border-slate-800 bg-slate-950/90 p-6 text-center">
        <p className="text-sm font-medium text-slate-300">Select a job node or card</p>
        <p className="mt-1 text-xs text-slate-400">
          Inspect why it fits, hover citations like [1] to highlight matching resume sections, and view gaps.
        </p>
      </aside>
    );
  }

  const pct = Math.round(job.score * 100);
  const color = getScoreColor(job.score);
  const fullJobText = `${job.title}\nSkills: ${job.skills}\n${job.description}`;

  return (
    <aside className="flex h-full flex-col overflow-hidden rounded-xl border border-slate-800 bg-slate-950/95">
      <div className="flex items-start justify-between gap-3 border-b border-slate-800 p-4">
        <div className="min-w-0">
          <div className="flex items-center gap-2">
            <span
              className="rounded-md px-2 py-0.5 text-xs font-bold"
              style={{ backgroundColor: `${color}22`, color }}
            >
              {pct}% match
            </span>
            <span className="font-mono text-[11px] text-slate-500">{job.jobId}</span>
          </div>
          <h2 className="mt-1.5 text-base font-semibold text-white">{job.title}</h2>
          <div className="mt-1 flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-slate-400">
            <span className="inline-flex items-center gap-1">
              <Building2 className="h-3.5 w-3.5" /> {job.company}
            </span>
            <span className="inline-flex items-center gap-1">
              <MapPin className="h-3.5 w-3.5" /> {job.location}
            </span>
            <span className="inline-flex items-center gap-1">
              <Briefcase className="h-3.5 w-3.5" /> {job.experienceLevel}
            </span>
          </div>
        </div>

        <button
          type="button"
          onClick={onClose}
          aria-label="Close job details"
          className="rounded-lg p-1.5 text-slate-400 hover:bg-slate-800 hover:text-white focus:outline-none focus:ring-2 focus:ring-sky-400"
        >
          <X className="h-4 w-4" />
        </button>
      </div>

      <div className="flex-1 space-y-5 overflow-y-auto p-4">
        <section>
          <h3 className="text-xs font-semibold uppercase tracking-wider text-sky-400">Why this job fits</h3>
          <p className="mt-1.5 text-sm leading-relaxed text-slate-200">{job.explanation}</p>
        </section>

        {job.matchingEvidence.length > 0 && (
          <section>
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Matching Evidence Summary
            </h3>
            <ul className="mt-1.5 list-disc space-y-1 pl-4 text-xs text-slate-300">
              {job.matchingEvidence.map((item, i) => (
                <li key={i}>{item}</li>
              ))}
            </ul>
          </section>
        )}

        <section>
          <div className="flex items-center justify-between">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Cited Resume Excerpts
            </h3>
            <span className="text-[11px] text-slate-500">Hover to highlight in 3D</span>
          </div>
          <div className="mt-2">
            <CitationList evidence={job.evidence} onHoverCitation={onHoverCitation} />
          </div>
        </section>

        <section>
          <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">Gaps to Address</h3>
          <div className="mt-2">
            <GapList gaps={job.gaps} />
          </div>
        </section>

        <section className="rounded-lg border border-slate-800/80 bg-slate-900/50 p-3">
          <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">Job Description</h3>
          <p className="mt-1.5 text-xs leading-relaxed text-slate-300">{job.description}</p>
          <p className="mt-2 text-[11px] text-slate-400">
            <strong className="text-slate-300">Skills:</strong> {job.skills}
          </p>
        </section>
      </div>

      <div className="border-t border-slate-800 p-3">
        <button
          type="button"
          onClick={() => onTailorJob(job.title, fullJobText)}
          className="flex w-full items-center justify-center gap-2 rounded-lg bg-sky-500 px-3 py-2 text-sm font-semibold text-slate-950 transition hover:bg-sky-400 focus:outline-none focus:ring-2 focus:ring-sky-300"
        >
          <Sparkles className="h-4 w-4" />
          Tailor Resume for This Job
        </button>
      </div>
    </aside>
  );
}
