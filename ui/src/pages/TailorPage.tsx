import { TailorEditor } from '../components/tailor/TailorEditor';
import { useAppStore } from '../store/useAppStore';

export function TailorPage() {
  const resumeId = useAppStore((s) => s.resumeId);
  const tailorPrefill = useAppStore((s) => s.tailorPrefill);

  if (!resumeId) {
    return (
      <div className="flex h-full items-center justify-center text-sm text-slate-400">
        Upload a resume first to tailor it for a job description.
      </div>
    );
  }

  return (
    <div className="flex h-full flex-col gap-3 p-4">
      <div>
        <h1 className="text-lg font-semibold text-white">Tailor Resume (Grounded RAG)</h1>
        <p className="text-xs text-slate-400">
          Retrieves your most relevant resume and project chunks, rewrites bullets without inventing facts, and exports to PDF.
        </p>
      </div>
      <div className="min-h-0 flex-1">
        <TailorEditor
          resumeId={resumeId}
          initialTitle={tailorPrefill?.title}
          initialDescription={tailorPrefill?.description}
        />
      </div>
    </div>
  );
}
