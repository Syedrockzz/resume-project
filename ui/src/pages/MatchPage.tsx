import { useEffect } from 'react';
import { Box, List, Loader2, RefreshCw } from 'lucide-react';
import { MatchGalaxyCanvas } from '../components/scene/MatchGalaxyCanvas';
import { JobDetailPanel } from '../components/panels/JobDetailPanel';
import { JobListView } from '../components/list/JobListView';
import {
  useIsNarrowScreen,
  useMatches,
  usePrefersReducedMotion,
  useResumeChunks,
} from '../hooks/useQueries';
import { useAppStore } from '../store/useAppStore';

const EXPERIENCE_OPTIONS = ['', 'Fresher', 'Junior', 'Mid'];

export function MatchPage() {
  const resumeId = useAppStore((s) => s.resumeId);
  const resumeFileName = useAppStore((s) => s.resumeFileName);
  const viewMode = useAppStore((s) => s.viewMode);
  const setViewMode = useAppStore((s) => s.setViewMode);
  const selectedJobId = useAppStore((s) => s.selectedJobId);
  const setSelectedJobId = useAppStore((s) => s.setSelectedJobId);
  const hoveredChunkId = useAppStore((s) => s.hoveredChunkId);
  const hoveredSection = useAppStore((s) => s.hoveredSection);
  const setHoveredCitation = useAppStore((s) => s.setHoveredCitation);
  const locationFilter = useAppStore((s) => s.locationFilter);
  const setLocationFilter = useAppStore((s) => s.setLocationFilter);
  const experienceFilter = useAppStore((s) => s.experienceFilter);
  const setExperienceFilter = useAppStore((s) => s.setExperienceFilter);
  const reducedMotionOverride = useAppStore((s) => s.reducedMotionOverride);
  const openTailorForJob = useAppStore((s) => s.openTailorForJob);

  const isNarrow = useIsNarrowScreen();
  const systemReduced = usePrefersReducedMotion();
  const reducedMotion = reducedMotionOverride ?? systemReduced;

  useEffect(() => {
    if (isNarrow && viewMode === '3d') {
      setViewMode('list');
    }
  }, [isNarrow, viewMode, setViewMode]);

  // Keyboard Escape clears job selection.
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setSelectedJobId(null);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [setSelectedJobId]);

  const { data: chunks = [] } = useResumeChunks(resumeId);
  const {
    data: matchResponse,
    isLoading,
    isFetching,
    isError,
    error,
    refetch,
  } = useMatches({
    resumeId,
    top: 10,
    location: locationFilter,
    experienceLevel: experienceFilter,
  });

  if (!resumeId) {
    return (
      <div className="flex h-full items-center justify-center text-sm text-slate-400">
        Upload a resume first to discover matching jobs.
      </div>
    );
  }

  const matches = matchResponse?.matches ?? [];
  const selectedJob = matches.find((m) => m.jobId === selectedJobId) ?? null;

  return (
    <div className="flex h-full flex-col gap-3 p-4">
      {/* Toolbar: Filters & View Mode Toggle */}
      <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-800 bg-slate-950/90 px-4 py-2.5">
        <div className="flex flex-wrap items-center gap-2">
          <input
            type="text"
            value={locationFilter}
            onChange={(e) => setLocationFilter(e.target.value)}
            placeholder="Filter location (e.g. Pune, Remote)"
            aria-label="Filter by location"
            className="w-48 rounded-lg border border-slate-700 bg-slate-900 px-2.5 py-1.5 text-xs text-white placeholder:text-slate-500 focus:border-sky-400 focus:outline-none"
          />

          <select
            value={experienceFilter}
            onChange={(e) => setExperienceFilter(e.target.value)}
            aria-label="Filter by experience level"
            className="rounded-lg border border-slate-700 bg-slate-900 px-2.5 py-1.5 text-xs text-white focus:border-sky-400 focus:outline-none"
          >
            {EXPERIENCE_OPTIONS.map((opt) => (
              <option key={opt || 'all'} value={opt}>
                {opt ? `${opt} level` : 'All experience levels'}
              </option>
            ))}
          </select>

          <button
            type="button"
            onClick={() => void refetch()}
            disabled={isFetching}
            className="inline-flex items-center gap-1 rounded-lg border border-slate-700 bg-slate-900 px-2.5 py-1.5 text-xs text-slate-200 hover:border-sky-400 disabled:opacity-50"
          >
            <RefreshCw className={`h-3.5 w-3.5 ${isFetching ? 'animate-spin' : ''}`} />
            Refresh
          </button>
        </div>

        {/* 3D vs Accessible List View Toggle */}
        <div className="inline-flex rounded-lg border border-slate-700 bg-slate-900 p-0.5" role="group" aria-label="View mode">
          <button
            type="button"
            onClick={() => setViewMode('3d')}
            aria-pressed={viewMode === '3d'}
            className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1 text-xs font-medium transition ${
              viewMode === '3d' ? 'bg-sky-500 text-slate-950' : 'text-slate-300 hover:text-white'
            }`}
          >
            <Box className="h-3.5 w-3.5" /> 3D Galaxy
          </button>
          <button
            type="button"
            onClick={() => setViewMode('list')}
            aria-pressed={viewMode === 'list'}
            className={`inline-flex items-center gap-1.5 rounded-md px-3 py-1 text-xs font-medium transition ${
              viewMode === 'list' ? 'bg-sky-500 text-slate-950' : 'text-slate-300 hover:text-white'
            }`}
          >
            <List className="h-3.5 w-3.5" /> List View
          </button>
        </div>
      </div>

      {/* Keyboard-accessible quick strip for all top matches */}
      {matches.length > 0 && (
        <div
          className="flex items-center gap-1.5 overflow-x-auto pb-0.5"
          role="navigation"
          aria-label="Keyboard job selector"
        >
          {matches.map((job, idx) => (
            <button
              key={job.jobId}
              type="button"
              onClick={() => setSelectedJobId(job.jobId)}
              className={`shrink-0 rounded-full border px-2.5 py-1 text-[11px] font-medium transition focus:outline-none focus:ring-2 focus:ring-sky-400 ${
                selectedJobId === job.jobId
                  ? 'border-sky-400 bg-sky-500/20 text-sky-200'
                  : 'border-slate-800 bg-slate-900/70 text-slate-300 hover:border-slate-600'
              }`}
            >
              #{idx + 1} {job.title} ({Math.round(job.score * 100)}%)
            </button>
          ))}
        </div>
      )}

      {/* Main content area */}
      {isLoading ? (
        <div className="flex flex-1 flex-col items-center justify-center gap-2 rounded-xl border border-slate-800 bg-slate-950/80 p-8 text-center">
          <Loader2 className="h-6 w-6 animate-spin text-sky-400" />
          <p className="text-sm font-medium text-white">Matching chunks & generating grounded explanations...</p>
          <p className="text-xs text-slate-400">
            Local Ollama models may take 10–30 seconds to write explanations for top jobs.
          </p>
        </div>
      ) : isError ? (
        <div className="flex flex-1 items-center justify-center rounded-xl border border-rose-500/30 bg-rose-950/30 p-8 text-sm text-rose-200">
          {error instanceof Error ? error.message : 'Failed to load job matches.'}
        </div>
      ) : (
        <div className="grid min-h-0 flex-1 grid-cols-1 gap-4 lg:grid-cols-12">
          <div className="min-h-[380px] lg:col-span-7 xl:col-span-8">
            {viewMode === '3d' ? (
              <MatchGalaxyCanvas
                mode="galaxy"
                resumeLabel={resumeFileName ?? 'Resume Core'}
                chunks={chunks}
                matches={matches}
                selectedJobId={selectedJobId}
                hoveredChunkId={hoveredChunkId}
                hoveredSection={hoveredSection}
                reducedMotion={reducedMotion}
                onSelectJob={(id) => setSelectedJobId(id)}
              />
            ) : (
              <JobListView
                matches={matches}
                selectedJobId={selectedJobId}
                onSelectJob={(id) => setSelectedJobId(id)}
              />
            )}
          </div>

          <div className="min-h-0 lg:col-span-5 xl:col-span-4">
            <JobDetailPanel
              job={selectedJob}
              onClose={() => setSelectedJobId(null)}
              onHoverCitation={setHoveredCitation}
              onTailorJob={openTailorForJob}
            />
          </div>
        </div>
      )}
    </div>
  );
}
