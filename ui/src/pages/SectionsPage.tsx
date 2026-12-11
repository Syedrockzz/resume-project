import { ArrowRight, Loader2 } from 'lucide-react';
import { MatchGalaxyCanvas } from '../components/scene/MatchGalaxyCanvas';
import { SectionDetailPanel } from '../components/panels/SectionDetailPanel';
import { usePrefersReducedMotion, useResumeChunks, useUpdateChunkSection } from '../hooks/useQueries';
import { useAppStore } from '../store/useAppStore';

export function SectionsPage() {
  const resumeId = useAppStore((s) => s.resumeId);
  const resumeFileName = useAppStore((s) => s.resumeFileName);
  const selectedChunkId = useAppStore((s) => s.selectedChunkId);
  const setSelectedChunkId = useAppStore((s) => s.setSelectedChunkId);
  const setActivePage = useAppStore((s) => s.setActivePage);
  const reducedMotionOverride = useAppStore((s) => s.reducedMotionOverride);

  const systemReduced = usePrefersReducedMotion();
  const reducedMotion = reducedMotionOverride ?? systemReduced;

  const { data: chunks = [], isLoading, isError, error } = useResumeChunks(resumeId);
  const updateMutation = useUpdateChunkSection(resumeId);

  if (!resumeId) {
    return (
      <div className="flex h-full items-center justify-center text-sm text-slate-400">
        Upload a resume first to inspect detected sections.
      </div>
    );
  }

  if (isLoading) {
    return (
      <div className="flex h-full items-center justify-center gap-2 text-sm text-slate-300">
        <Loader2 className="h-4 w-4 animate-spin text-sky-400" /> Loading resume chunks...
      </div>
    );
  }

  if (isError) {
    return (
      <div className="flex h-full items-center justify-center text-sm text-rose-400">
        {error instanceof Error ? error.message : 'Failed to load resume sections.'}
      </div>
    );
  }

  return (
    <div className="flex h-full flex-col gap-3 p-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h1 className="text-lg font-semibold text-white">Resume Sections · {resumeFileName}</h1>
          <p className="text-xs text-slate-400">
            Verify how your resume was chunked before launching the Match Galaxy.
          </p>
        </div>
        <button
          type="button"
          onClick={() => setActivePage('matches')}
          className="inline-flex items-center gap-2 rounded-lg bg-sky-500 px-4 py-2 text-xs font-semibold text-slate-950 hover:bg-sky-400"
        >
          Find Matching Jobs <ArrowRight className="h-4 w-4" />
        </button>
      </div>

      <div className="grid min-h-0 flex-1 grid-cols-1 gap-4 lg:grid-cols-12">
        <div className="min-h-[340px] lg:col-span-7">
          <MatchGalaxyCanvas
            mode="sections"
            resumeLabel={resumeFileName ?? 'Resume Core'}
            chunks={chunks}
            selectedChunkId={selectedChunkId ?? chunks[0]?.chunkId ?? null}
            reducedMotion={reducedMotion}
            onSelectChunk={(id) => setSelectedChunkId(id)}
          />
        </div>
        <div className="min-h-0 lg:col-span-5">
          <SectionDetailPanel
            chunks={chunks}
            selectedChunkId={selectedChunkId}
            onSelectChunk={(id) => setSelectedChunkId(id)}
            onUpdateSection={async (chunkId, section) => {
              await updateMutation.mutateAsync({ chunkId, section });
            }}
            isUpdating={updateMutation.isPending}
          />
        </div>
      </div>
    </div>
  );
}
