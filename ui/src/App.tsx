import { apiClient } from './api/client';
import { useHealth, usePrefersReducedMotion } from './hooks/useQueries';
import { MatchPage } from './pages/MatchPage';
import { SectionsPage } from './pages/SectionsPage';
import { TailorPage } from './pages/TailorPage';
import { UploadPage } from './pages/UploadPage';
import { useAppStore, type AppPage } from './store/useAppStore';

const NAV_ITEMS: { id: AppPage; label: string; requiresResume?: boolean }[] = [
  { id: 'upload', label: 'Upload' },
  { id: 'sections', label: 'Sections', requiresResume: true },
  { id: 'matches', label: 'Matches', requiresResume: true },
  { id: 'tailor', label: 'Tailor', requiresResume: true },
];

export function App() {
  const resumeId = useAppStore((s) => s.resumeId);
  const activePage = useAppStore((s) => s.activePage);
  const setActivePage = useAppStore((s) => s.setActivePage);
  const clearResume = useAppStore((s) => s.clearResume);
  const reducedMotionOverride = useAppStore((s) => s.reducedMotionOverride);
  const setReducedMotionOverride = useAppStore((s) => s.setReducedMotionOverride);

  const systemReduced = usePrefersReducedMotion();
  const effectiveReduced = reducedMotionOverride ?? systemReduced;
  const { data: health } = useHealth();

  const handleDeleteResume = async () => {
    if (!resumeId) return;
    try {
      await apiClient.deleteResume(resumeId);
    } catch {
      // Clear local state even if backend record was already removed.
    }
    clearResume();
  };

  return (
    <div className={`flex min-h-screen flex-col text-cosmos-ink ${effectiveReduced ? 'reduced-motion' : ''}`}>
      <header className="flex flex-wrap items-center justify-between gap-3 px-5 py-4 lg:px-10">
        <button
          type="button"
          onClick={() => setActivePage('upload')}
          className="text-left text-lg font-bold tracking-wide text-cosmos-ink focus-visible:outline-none"
        >
          Resume<span className="text-cosmos-star">Rag</span>
        </button>

        <nav aria-label="Progress">
          <ol className="flex flex-wrap items-center gap-1.5 text-sm">
            {NAV_ITEMS.map((item) => {
              const disabled = Boolean(item.requiresResume && !resumeId);
              const active = activePage === item.id;
              return (
                <li key={item.id} aria-current={active ? 'step' : undefined}>
                  <button
                    type="button"
                    disabled={disabled}
                    onClick={() => setActivePage(item.id)}
                    className={`rounded-full px-3.5 py-1.5 transition ${
                      active
                        ? 'bg-cosmos-900 text-cosmos-ink shadow-[inset_0_0_0_1px_#343b8f]'
                        : disabled
                          ? 'cursor-not-allowed text-cosmos-muted/40'
                          : 'text-cosmos-muted hover:text-cosmos-ink'
                    }`}
                  >
                    {item.label}
                  </button>
                </li>
              );
            })}
          </ol>
        </nav>

        <div className="flex items-center gap-2">
          <span
            title={health?.databaseError ?? 'Backend status'}
            className={`inline-flex items-center gap-1.5 rounded-full border px-2.5 py-1 text-xs ${
              health?.databaseReady
                ? 'border-cosmos-ok/40 bg-cosmos-900/80 text-cosmos-ok'
                : 'border-cosmos-line bg-cosmos-900/70 text-cosmos-muted'
            }`}
          >
            <span
              className={`h-1.5 w-1.5 rounded-full ${
                health?.databaseReady ? 'bg-cosmos-ok' : 'bg-cosmos-star'
              }`}
            />
            {health?.databaseReady ? `${health.jobCount} jobs` : 'API / DB offline'}
          </span>

          <button
            type="button"
            onClick={() => setReducedMotionOverride(!effectiveReduced)}
            className="rounded-full border border-cosmos-line bg-cosmos-900/70 px-3 py-1 text-xs text-cosmos-muted hover:text-cosmos-ink"
            title="Toggle 3D motion"
          >
            {effectiveReduced ? 'Motion: Off' : 'Motion: On'}
          </button>

          {resumeId && (
            <button
              type="button"
              onClick={() => void handleDeleteResume()}
              className="rounded-full border border-cosmos-line bg-cosmos-900/70 px-3 py-1 text-xs text-rose-200 hover:border-rose-400"
            >
              Delete data
            </button>
          )}
        </div>
      </header>

      <main className="flex min-h-0 flex-1 flex-col">
        {activePage === 'upload' && <UploadPage />}
        {activePage === 'sections' && <SectionsPage />}
        {activePage === 'matches' && <MatchPage />}
        {activePage === 'tailor' && <TailorPage />}
      </main>
    </div>
  );
}

export default App;
