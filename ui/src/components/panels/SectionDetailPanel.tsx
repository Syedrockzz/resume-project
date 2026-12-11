import { useState } from 'react';
import { Check } from 'lucide-react';
import type { ResumeChunk } from '../../types/api';
import { getSectionColor } from '../scene/layout';

const SECTION_OPTIONS = [
  'skills',
  'experience',
  'projects',
  'education',
  'summary',
  'certifications',
  'general',
];

interface SectionDetailPanelProps {
  chunks: ResumeChunk[];
  selectedChunkId: string | null;
  onSelectChunk: (chunkId: string) => void;
  onUpdateSection: (chunkId: string, section: string) => Promise<void>;
  isUpdating: boolean;
}

export function SectionDetailPanel({
  chunks,
  selectedChunkId,
  onSelectChunk,
  onUpdateSection,
  isUpdating,
}: SectionDetailPanelProps) {
  const selected = chunks.find((c) => c.chunkId === selectedChunkId) ?? chunks[0] ?? null;
  const [savedNotice, setSavedNotice] = useState(false);

  const handleSectionChange = async (newSection: string) => {
    if (!selected || selected.section === newSection) return;
    await onUpdateSection(selected.chunkId, newSection);
    setSavedNotice(true);
    setTimeout(() => setSavedNotice(false), 1800);
  };

  return (
    <aside className="flex h-full flex-col overflow-hidden rounded-xl border border-slate-800 bg-slate-950/95">
      <div className="border-b border-slate-800 p-4">
        <h2 className="text-sm font-semibold text-white">Detected Resume Sections ({chunks.length})</h2>
        <p className="mt-1 text-xs text-slate-400">
          Select any node or chunk below to inspect its text and fix misclassified headings.
        </p>
      </div>

      <div className="flex max-h-48 flex-wrap gap-1.5 overflow-y-auto border-b border-slate-800 p-3">
        {chunks.map((chunk) => {
          const active = selected?.chunkId === chunk.chunkId;
          const color = getSectionColor(chunk.section);
          return (
            <button
              key={chunk.chunkId}
              type="button"
              onClick={() => onSelectChunk(chunk.chunkId)}
              className={`rounded-lg border px-2.5 py-1 text-xs font-medium capitalize transition focus:outline-none focus:ring-2 focus:ring-sky-400 ${
                active
                  ? 'border-sky-400 bg-slate-800 text-white'
                  : 'border-slate-800 bg-slate-900/70 text-slate-300 hover:border-slate-600'
              }`}
            >
              <span
                className="mr-1.5 inline-block h-2 w-2 rounded-full"
                style={{ backgroundColor: color }}
              />
              {chunk.section} #{chunk.chunkIndex + 1}
            </button>
          );
        })}
      </div>

      {selected ? (
        <div className="flex flex-1 flex-col gap-4 overflow-y-auto p-4">
          <div className="flex items-center justify-between gap-2">
            <label htmlFor="section-select" className="text-xs font-medium text-slate-300">
              Section Label
            </label>
            <div className="flex items-center gap-2">
              {savedNotice && (
                <span className="inline-flex items-center gap-1 text-xs text-emerald-400">
                  <Check className="h-3.5 w-3.5" /> Saved
                </span>
              )}
              <select
                id="section-select"
                value={selected.section}
                disabled={isUpdating}
                onChange={(e) => void handleSectionChange(e.target.value)}
                className="rounded-lg border border-slate-700 bg-slate-900 px-2.5 py-1 text-xs capitalize text-white focus:border-sky-400 focus:outline-none"
              >
                {SECTION_OPTIONS.map((opt) => (
                  <option key={opt} value={opt}>
                    {opt}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div className="flex-1 rounded-lg border border-slate-800 bg-slate-900/60 p-3 text-xs leading-relaxed text-slate-200 whitespace-pre-wrap">
            {selected.content}
          </div>
        </div>
      ) : (
        <div className="p-6 text-center text-xs text-slate-400">No chunks found for this resume.</div>
      )}
    </aside>
  );
}
