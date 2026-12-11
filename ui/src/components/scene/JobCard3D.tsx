import { useState } from 'react';
import { Html } from '@react-three/drei';
import type { JobMatch } from '../../types/api';
import { getScoreColor, type Vec3 } from './layout';

interface JobCard3DProps {
  job: JobMatch;
  position: Vec3;
  isSelected: boolean;
  onSelect: (jobId: string) => void;
}

export function JobCard3D({ job, position, isSelected, onSelect }: JobCard3DProps) {
  const [hovered, setHovered] = useState(false);
  const color = getScoreColor(job.score);
  const pct = Math.round(job.score * 100);

  return (
    <group position={position}>
      <mesh
        onClick={(e) => {
          e.stopPropagation();
          onSelect(job.jobId);
        }}
        onPointerOver={(e) => {
          e.stopPropagation();
          setHovered(true);
          document.body.style.cursor = 'pointer';
        }}
        onPointerOut={() => {
          setHovered(false);
          document.body.style.cursor = 'auto';
        }}
      >
        <octahedronGeometry args={[isSelected || hovered ? 0.42 : 0.32, 0]} />
        <meshStandardMaterial
          color={color}
          emissive={color}
          emissiveIntensity={isSelected ? 1.15 : hovered ? 0.8 : 0.35}
          roughness={0.25}
          metalness={0.35}
        />
      </mesh>
      <Html position={[0, 0.62, 0]} center distanceFactor={13} zIndexRange={[20, 0]}>
        <button
          type="button"
          onClick={() => onSelect(job.jobId)}
          aria-pressed={isSelected}
          className={`w-44 rounded-lg border px-2.5 py-1.5 text-left backdrop-blur transition focus:outline-none focus:ring-2 focus:ring-sky-400 ${
            isSelected
              ? 'border-sky-400 bg-slate-900/95 shadow-lg shadow-sky-500/25'
              : hovered
                ? 'border-slate-400/70 bg-slate-900/90'
                : 'border-slate-700/70 bg-slate-950/85'
          }`}
        >
          <div className="flex items-center justify-between gap-1.5">
            <span className="truncate text-[11px] font-semibold text-slate-100">{job.title}</span>
            <span
              className="shrink-0 rounded px-1.5 py-0.5 text-[10px] font-bold"
              style={{ backgroundColor: `${color}22`, color }}
            >
              {pct}%
            </span>
          </div>
          <div className="mt-0.5 truncate text-[10px] text-slate-400">
            {job.company} · {job.location}
          </div>
        </button>
      </Html>
    </group>
  );
}
