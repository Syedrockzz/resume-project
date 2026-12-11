import { AlertTriangle, CheckCircle2 } from 'lucide-react';

interface GapListProps {
  gaps: string[];
}

export function GapList({ gaps }: GapListProps) {
  if (gaps.length === 0) {
    return (
      <div className="flex items-center gap-2 rounded-lg border border-emerald-500/30 bg-emerald-950/30 p-2.5 text-xs text-emerald-200">
        <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-400" />
        <span>No obvious gaps found in the retrieved resume excerpts.</span>
      </div>
    );
  }

  return (
    <ul className="space-y-1.5">
      {gaps.map((gap, index) => (
        <li
          key={`${gap}-${index}`}
          className="flex items-start gap-2 rounded-lg border border-amber-500/25 bg-amber-950/25 px-2.5 py-1.5 text-xs text-amber-100"
        >
          <AlertTriangle className="mt-0.5 h-3.5 w-3.5 shrink-0 text-amber-400" />
          <span>{gap}</span>
        </li>
      ))}
    </ul>
  );
}
