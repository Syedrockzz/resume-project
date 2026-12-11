import { Canvas } from '@react-three/fiber';
import { Line, Stars } from '@react-three/drei';
import type { JobMatch, ResumeChunk } from '../../types/api';
import {
  computeChunkNodePositions,
  computeJobPositions,
  computeSectionNodePositions,
  type Vec3,
} from './layout';
import { ResumeCore } from './ResumeCore';
import { SectionNode } from './SectionNode';
import { JobCard3D } from './JobCard3D';
import { EvidenceLinks } from './EvidenceLinks';
import { CameraRig } from './CameraRig';

interface MatchGalaxyCanvasProps {
  mode: 'sections' | 'galaxy';
  resumeLabel: string;
  chunks: ResumeChunk[];
  matches?: JobMatch[];
  selectedJobId?: string | null;
  selectedChunkId?: string | null;
  hoveredChunkId?: string | null;
  hoveredSection?: string | null;
  reducedMotion: boolean;
  onSelectJob?: (jobId: string | null) => void;
  onSelectChunk?: (chunkId: string) => void;
}

export function MatchGalaxyCanvas({
  mode,
  resumeLabel,
  chunks,
  matches = [],
  selectedJobId = null,
  selectedChunkId = null,
  hoveredChunkId = null,
  hoveredSection = null,
  reducedMotion,
  onSelectJob,
  onSelectChunk,
}: MatchGalaxyCanvasProps) {
  const sectionPositions = computeSectionNodePositions(chunks);
  const chunkPositions = computeChunkNodePositions(chunks);
  const jobPositions = computeJobPositions(matches);

  const selectedJobPos: Vec3 | null =
    mode === 'galaxy' && selectedJobId ? jobPositions.get(selectedJobId) ?? null : null;

  return (
    <div className="relative h-full w-full overflow-hidden rounded-xl border border-cosmos-line bg-cosmos-950">
      <Canvas
        dpr={[1, 2]}
        camera={{ position: [0, 6.5, 13.5], fov: 48 }}
        onPointerMissed={() => onSelectJob?.(null)}
      >
        <color attach="background" args={['#0f1238']} />
        <ambientLight intensity={0.65} />
        <pointLight position={[8, 10, 8]} intensity={1.4} color="#8a97ff" />
        <pointLight position={[-8, -6, -8]} intensity={0.8} color="#ffc857" />

        <Stars
          radius={55}
          depth={30}
          count={900}
          factor={2.5}
          saturation={0.2}
          fade
          speed={reducedMotion ? 0 : 0.4}
        />

        <ResumeCore label={resumeLabel} reducedMotion={reducedMotion} />

        {mode === 'sections'
          ? chunks.map((chunk) => {
              const pos = chunkPositions.get(chunk.chunkId);
              if (!pos) return null;
              return (
                <group key={chunk.chunkId}>
                  <Line points={[[0, 0, 0], pos]} color="#334155" lineWidth={1} transparent opacity={0.55} />
                  <SectionNode
                    label={`${chunk.section} #${chunk.chunkIndex + 1}`}
                    section={chunk.section}
                    position={pos}
                    isSelected={selectedChunkId === chunk.chunkId}
                    reducedMotion={reducedMotion}
                    onSelect={() => onSelectChunk?.(chunk.chunkId)}
                  />
                </group>
              );
            })
          : Array.from(sectionPositions.entries()).map(([section, pos]) => {
              const isHighlighted =
                (hoveredSection !== null && hoveredSection.toLowerCase() === section) ||
                chunks.some((c) => c.chunkId === hoveredChunkId && c.section.toLowerCase() === section);

              return (
                <group key={section}>
                  <Line points={[[0, 0, 0], pos]} color="#1e293b" lineWidth={1} transparent opacity={0.5} />
                  <SectionNode
                    label={section}
                    section={section}
                    position={pos}
                    isHighlighted={isHighlighted}
                    reducedMotion={reducedMotion}
                  />
                </group>
              );
            })}

        {mode === 'galaxy' && (
          <>
            <EvidenceLinks
              matches={matches}
              jobPositions={jobPositions}
              sectionPositions={sectionPositions}
              selectedJobId={selectedJobId}
              hoveredChunkId={hoveredChunkId}
              hoveredSection={hoveredSection}
            />
            {matches.map((job) => {
              const pos = jobPositions.get(job.jobId);
              if (!pos) return null;
              return (
                <JobCard3D
                  key={job.jobId}
                  job={job}
                  position={pos}
                  isSelected={selectedJobId === job.jobId}
                  onSelect={(id) => onSelectJob?.(id)}
                />
              );
            })}
          </>
        )}

        <CameraRig targetPosition={selectedJobPos} reducedMotion={reducedMotion} />
      </Canvas>

      <div className="pointer-events-none absolute bottom-3 left-3 flex flex-wrap gap-2 text-[11px] text-slate-400">
        <span className="rounded-md border border-slate-800 bg-slate-950/85 px-2 py-1">
          Drag to orbit · Scroll to zoom · Click a node to inspect
        </span>
      </div>
    </div>
  );
}
