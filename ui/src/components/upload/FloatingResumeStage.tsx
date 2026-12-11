import { useRef, useState } from 'react';

interface FloatingResumeStageProps {
  inert: boolean;
  onFileSelected: (file: File) => void;
}

export function FloatingResumeStage({ inert, onFileSelected }: FloatingResumeStageProps) {
  const inputRef = useRef<HTMLInputElement>(null);
  const [over, setOver] = useState(false);

  return (
    <div className="resume-stage grid min-h-[400px] place-items-center lg:min-h-[440px]">
      <label
        className={`resume-drop ${over ? 'over' : ''} ${inert ? 'inert' : ''}`}
        onDragEnter={(e) => {
          if (inert) return;
          e.preventDefault();
          setOver(true);
        }}
        onDragOver={(e) => {
          if (inert) return;
          e.preventDefault();
          setOver(true);
        }}
        onDragLeave={(e) => {
          e.preventDefault();
          setOver(false);
        }}
        onDrop={(e) => {
          e.preventDefault();
          setOver(false);
          if (inert) return;
          const file = e.dataTransfer.files?.[0];
          if (file) onFileSelected(file);
        }}
      >
        <span className="resume-ring a" aria-hidden="true" />
        <span className="resume-ring b" aria-hidden="true" />
        <span className="resume-dot" aria-hidden="true" />
        <span className="resume-dot two" aria-hidden="true" />

        <span className="resume-sheet" aria-hidden="true">
          <i className="t" />
          <i className="w" />
          <i className="m" />
          <i className="s" />
          <i className="w" />
          <i className="m" />
          <i className="w" />
          <i className="s" />
          <i className="m" />
        </span>

        <span className="resume-hint absolute bottom-2 left-0 right-0 text-center text-[1.05rem] text-cosmos-ink">
          Drop a PDF or Word file here
          <small className="block text-[0.9rem] text-cosmos-muted">
            or press to choose one. Up to 5 MB.
          </small>
        </span>

        <input
          ref={inputRef}
          type="file"
          accept=".pdf,.docx"
          disabled={inert}
          aria-label="Choose your resume file"
          className="absolute inset-0 cursor-pointer opacity-0"
          onChange={(e) => {
            const file = e.target.files?.[0];
            if (file) onFileSelected(file);
            e.target.value = '';
          }}
        />
      </label>
    </div>
  );
}
