import { getSectionColor } from '../scene/layout';
import type { MatchEvidence } from '../../types/api';

interface CitationListProps {
  evidence: MatchEvidence[];
  onHoverCitation: (chunkId: string | null, section: string | null) => void;
}

export function CitationList({ evidence, onHoverCitation }: CitationListProps) {
  if (evidence.length === 0) {
    return <p className="text-xs text-slate-400">No citations available for this match.</p>;
  }

  return (
    <ul className="space-y-2">
      {evidence.map((item) => {
        const color = getSectionColor(item.section);
        return (
          <li key={item.chunkId}>
            <div
              tabIndex={0}
              onMouseEnter={() => onHoverCitation(item.chunkId, item.section)}
              onMouseLeave={() => onHoverCitation(null, null)}
              onFocus={() => onHoverCitation(item.chunkId, item.section)}
              onBlur={() => onHoverCitation(null, null)}
              className="rounded-lg border border-slate-800 bg-slate-900/75 p-2.5 text-xs transition hover:border-sky-400/60 focus:border-sky-400 focus:outline-none"
            >
              <div className="mb-1 flex items-center justify-between gap-2">
                <div className="flex items-center gap-1.5">
                  <span className="rounded bg-sky-500/20 px-1.5 py-0.5 font-mono text-[11px] font-bold text-sky-300">
                    [{item.citation}]
                  </span>
                  <span
                    className="rounded px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide"
                    style={{ backgroundColor: `${color}22`, color }}
                  >
                    {item.section}
                  </span>
                </div>
                <span className="text-[11px] text-slate-400">
                  {Math.round(item.similarity * 100)}% similarity
                </span>
              </div>
              <p className="line-clamp-4 leading-relaxed text-slate-300">{item.text}</p>
            </div>
          </li>
        );
      })}
    </ul>
  );
}
