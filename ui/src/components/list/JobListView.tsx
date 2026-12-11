import { Building2, MapPin, Briefcase } from 'lucide-react';
import type { JobMatch } from '../../types/api';
import { getScoreColor } from '../scene/layout';

interface JobListViewProps {
  matches: JobMatch[];
  selectedJobId: string | null;
  onSelectJob: (jobId: string) => void;
}

export function JobListView({ matches, selectedJobId, onSelectJob }: JobListViewProps) {
  if (matches.length === 0) {
    return (
      <div className="flex h-full items-center justify-center rounded-xl border border-slate-800 bg-slate-950/70 p-8 text-center text-sm text-slate-400">
        No matching jobs found for the active filters.
      </div>
    );
  }

  return (
    <div className="h-full space-y-3 overflow-y-auto pr-1" role="list" aria-label="Matched jobs list">
      {matches.map((job, idx) => {
        const isSelected = job.jobId === selectedJobId;
        const pct = Math.round(job.score * 100);
        const color = getScoreColor(job.score);

        return (
          <button
            key={job.jobId}
            type="button"
            role="listitem"
            aria-pressed={isSelected}
            onClick={() => onSelectJob(job.jobId)}
            className={`w-full rounded-xl border p-4 text-left transition focus:outline-none focus:ring-2 focus:ring-sky-400 ${
              isSelected
                ? 'border-sky-400 bg-slate-900 shadow-lg shadow-sky-500/10'
                : 'border-slate-800 bg-slate-950/85 hover:border-slate-600 hover:bg-slate-900/70'
            }`}
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <div className="flex items-center gap-2">
                  <span className="text-xs font-mono text-slate-500">#{idx + 1}</span>
                  <h3 className="text-sm font-semibold text-white">{job.title}</h3>
                </div>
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

              <span
                className="shrink-0 rounded-md px-2 py-1 text-xs font-bold"
                style={{ backgroundColor: `${color}22`, color }}
              >
                {pct}%
              </span>
            </div>

            <p className="mt-2.5 line-clamp-2 text-xs leading-relaxed text-slate-300">
              {job.explanation}
            </p>

            <div className="mt-3 flex flex-wrap gap-1.5">
              {job.evidence.map((ev) => (
                <span
                  key={ev.chunkId}
                  className="rounded border border-slate-700 bg-slate-900 px-2 py-0.5 text-[11px] text-slate-300"
                >
                  [{ev.citation}] {ev.section} ({Math.round(ev.similarity * 100)}%)
                </span>
              ))}
            </div>
          </button>
        );
      })}
    </div>
  );
}
