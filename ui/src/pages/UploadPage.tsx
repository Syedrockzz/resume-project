import { useState } from 'react';
import { apiClient } from '../api/client';
import { BuildResumeForm } from '../components/upload/BuildResumeForm';
import { FloatingResumeStage } from '../components/upload/FloatingResumeStage';
import { useAppStore } from '../store/useAppStore';

type EntryMode = 'upload' | 'build';
type StepState = 'idle' | 'doing' | 'done';

const MAX_FILE_BYTES = 5 * 1024 * 1024;
const PROGRESS_LABELS = [
  'Reading your file',
  'Splitting it into sections',
  'Embedding each section',
];

export function UploadPage() {
  const [mode, setMode] = useState<EntryMode>('upload');
  const [selectedFileName, setSelectedFileName] = useState<string | null>(null);
  const [stepStates, setStepStates] = useState<StepState[] | null>(null);
  const [error, setError] = useState('');
  const [uploadReady, setUploadReady] = useState(false);

  const resumeId = useAppStore((s) => s.resumeId);
  const resumeFileName = useAppStore((s) => s.resumeFileName);
  const setResume = useAppStore((s) => s.setResume);
  const clearResume = useAppStore((s) => s.clearResume);
  const setActivePage = useAppStore((s) => s.setActivePage);

  const handleFileSelected = async (file: File) => {
    setError('');
    if (!/\.(pdf|docx)$/i.test(file.name)) {
      setError('That file type isn’t supported. Choose a PDF or a Word (.docx) file.');
      return;
    }
    if (file.size === 0) {
      setError('That file is empty. Choose a valid PDF or Word (.docx) file.');
      return;
    }
    if (file.size > MAX_FILE_BYTES) {
      setError('That file is over 5 MB. Choose a smaller one.');
      return;
    }

    setSelectedFileName(file.name);
    setUploadReady(false);
    setStepStates(['doing', 'idle', 'idle']);

    try {
      const response = await apiClient.uploadResume(file, (pct) => {
        if (pct < 40) {
          setStepStates(['doing', 'idle', 'idle']);
        } else if (pct < 70) {
          setStepStates(['done', 'doing', 'idle']);
        } else {
          setStepStates(['done', 'done', 'doing']);
        }
      });

      setStepStates(['done', 'done', 'done']);
      setUploadReady(true);
      setResume(response.resumeId, response.fileName, false);
    } catch (err) {
      setStepStates(null);
      setUploadReady(false);
      setError(err instanceof Error ? err.message : 'Could not process resume.');
    }
  };

  const handleDeleteData = async (e: React.MouseEvent) => {
    e.preventDefault();
    if (resumeId) {
      try {
        await apiClient.deleteResume(resumeId);
      } catch {
        // Ignore if already deleted on backend.
      }
    }
    clearResume();
    setSelectedFileName(null);
    setStepStates(null);
    setUploadReady(false);
    setError('');
  };

  const displayFileName = selectedFileName ?? resumeFileName;
  const canReviewSections = uploadReady || Boolean(resumeId);

  return (
    <div className="mx-auto flex w-full max-w-[1180px] flex-1 flex-col justify-center px-5 pb-14 pt-4 lg:px-10">
      <div className="grid grid-cols-1 items-center gap-8 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.05fr)]">
        {/* Left Column: Hero copy, mode switch, upload progress OR build form */}
        <section>
          <h1 className="m-0 mb-4 max-w-[12ch] text-[clamp(2.2rem,4.6vw,3.5rem)] font-bold leading-[1.08] text-cosmos-ink">
            Drop your resume. See where it fits.
          </h1>
          <p className="m-0 mb-7 max-w-[44ch] text-[1.08rem] text-cosmos-muted">
            We read your resume, split it into sections, and match each one to job postings. Everything runs on your
            computer, so your resume stays with you.
          </p>

          <fieldset
            aria-label="Do you have a resume?"
            className="mb-6 inline-flex rounded-xl border-0 bg-cosmos-900 p-1 shadow-[inset_0_0_0_1px_#343b8f]"
          >
            <label className="relative">
              <input
                type="radio"
                name="entryMode"
                value="upload"
                checked={mode === 'upload'}
                onChange={() => setMode('upload')}
                className="peer absolute opacity-0"
              />
              <span className="block cursor-pointer rounded-[9px] px-4 py-2 text-sm text-cosmos-muted transition peer-checked:bg-cosmos-star peer-checked:font-bold peer-checked:text-[#241a00] peer-focus-visible:outline peer-focus-visible:outline-[3px] peer-focus-visible:outline-offset-[3px] peer-focus-visible:outline-cosmos-star">
                I have a resume
              </span>
            </label>
            <label className="relative">
              <input
                type="radio"
                name="entryMode"
                value="build"
                checked={mode === 'build'}
                onChange={() => setMode('build')}
                className="peer absolute opacity-0"
              />
              <span className="block cursor-pointer rounded-[9px] px-4 py-2 text-sm text-cosmos-muted transition peer-checked:bg-cosmos-star peer-checked:font-bold peer-checked:text-[#241a00] peer-focus-visible:outline peer-focus-visible:outline-[3px] peer-focus-visible:outline-offset-[3px] peer-focus-visible:outline-cosmos-star">
                I don’t have one yet
              </span>
            </label>
          </fieldset>

          {mode === 'upload' ? (
            <div>
              <p className="m-0 mb-3.5 text-cosmos-muted">
                {displayFileName ? displayFileName : 'No file chosen yet.'}
              </p>

              {stepStates && (
                <ul aria-live="polite" className="m-0 mb-5 grid max-w-[360px] list-none gap-2 p-0">
                  {PROGRESS_LABELS.map((label, idx) => {
                    const state = stepStates[idx] ?? 'idle';
                    return (
                      <li
                        key={label}
                        className={`flex items-center gap-2.5 ${
                          state === 'idle' ? 'text-cosmos-muted' : 'text-cosmos-ink'
                        }`}
                      >
                        <span
                          aria-hidden="true"
                          className={
                            state === 'done'
                              ? 'h-3 w-3 rounded-full border-2 border-cosmos-ok bg-cosmos-ok'
                              : state === 'doing'
                                ? 'step-doing-dot h-3 w-3 animate-spin rounded-full border-2 border-cosmos-star border-t-transparent'
                                : 'h-3 w-3 rounded-full border-2 border-cosmos-line'
                          }
                        />
                        <span>{label}</span>
                      </li>
                    );
                  })}
                </ul>
              )}

              <button
                type="button"
                disabled={!canReviewSections}
                onClick={() => setActivePage('sections')}
                className={`inline-block rounded-[10px] bg-cosmos-star px-[22px] py-[13px] text-base font-bold text-[#241a00] transition ${
                  canReviewSections ? 'hover:brightness-105' : 'pointer-events-none opacity-40'
                }`}
              >
                Review my sections
              </button>

              <p role="alert" className="m-0 mt-2.5 min-h-[1.4em] text-sm text-[#ffb4b4]">
                {error}
              </p>

              <p className="mt-5 text-[0.9rem] text-cosmos-muted">
                Already uploaded one?{' '}
                <a href="#delete" onClick={(e) => void handleDeleteData(e)} className="underline">
                  Delete my data
                </a>
              </p>
            </div>
          ) : (
            <BuildResumeForm
              onBuilt={(res) => {
                setResume(res.resumeId, res.fileName, true);
              }}
            />
          )}
        </section>

        {/* Right Column: Floating 3D Resume Stage (dimmed & inert when building from scratch) */}
        <div className={mode === 'build' ? 'lg:sticky lg:top-8 lg:self-start' : ''}>
          <FloatingResumeStage
            inert={mode === 'build'}
            onFileSelected={(file) => void handleFileSelected(file)}
          />
        </div>
      </div>
    </div>
  );
}
