import { Line } from '@react-three/drei';
import type { JobMatch } from '../../types/api';
import { getSectionColor, type Vec3 } from './layout';

interface EvidenceLinksProps {
  matches: JobMatch[];
  jobPositions: Map<string, Vec3>;
  sectionPositions: Map<string, Vec3>;
  selectedJobId: string | null;
  hoveredChunkId: string | null;
  hoveredSection: string | null;
}

export function EvidenceLinks({
  matches,
  jobPositions,
  sectionPositions,
  selectedJobId,
  hoveredChunkId,
  hoveredSection,
}: EvidenceLinksProps) {
  return (
    <group>
      {matches.map((job) => {
        const jobPos = jobPositions.get(job.jobId);
        if (!jobPos) return null;

        const isJobSelected = selectedJobId === job.jobId;
        // Show only selected job's links in detail, or subtle top links when none selected.
        if (selectedJobId && !isJobSelected) {
          return null;
        }

        // Deduplicate by section for clean links while preserving strongest similarity.
        const bySection = new Map<string, { similarity: number; chunkId: string }>();
        for (const ev of job.evidence) {
          const sec = ev.section.toLowerCase();
          const existing = bySection.get(sec);
          if (!existing || ev.similarity > existing.similarity) {
            bySection.set(sec, { similarity: ev.similarity, chunkId: ev.chunkId });
          }
        }

        return Array.from(bySection.entries()).map(([section, info]) => {
          const secPos = sectionPositions.get(section);
          if (!secPos) return null;

          const isCitationHovered =
            isJobSelected &&
            ((hoveredChunkId && info.chunkId === hoveredChunkId) ||
              (hoveredSection && hoveredSection.toLowerCase() === section));

          const lineColor = isCitationHovered ? '#ffffff' : getSectionColor(section);
          const lineWidth = isCitationHovered
            ? 4.2
            : isJobSelected
              ? 1.5 + info.similarity * 2.2
              : 0.8 + info.similarity * 0.9;
          const opacity = isCitationHovered ? 1 : isJobSelected ? 0.85 : 0.22;

          return (
            <Line
              key={`${job.jobId}-${section}`}
              points={[secPos, jobPos]}
              color={lineColor}
              lineWidth={lineWidth}
              transparent
              opacity={opacity}
            />
          );
        });
      })}
    </group>
  );
}
