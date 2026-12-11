import type { JobMatch, ResumeChunk } from '../../types/api';

export type Vec3 = [number, number, number];

const SECTION_COLORS: Record<string, string> = {
  skills: '#38bdf8',
  experience: '#a78bfa',
  projects: '#34d399',
  education: '#fbbf24',
  summary: '#f472b6',
  certifications: '#fb923c',
  general: '#94a3b8',
};

export function getSectionColor(section: string): string {
  return SECTION_COLORS[section.toLowerCase()] ?? '#94a3b8';
}

export function getScoreColor(score: number): string {
  if (score >= 0.78) return '#34d399';
  if (score >= 0.65) return '#38bdf8';
  if (score >= 0.52) return '#fbbf24';
  return '#94a3b8';
}

export function computeSectionNodePositions(chunks: ResumeChunk[]): Map<string, Vec3> {
  const uniqueSections = Array.from(new Set(chunks.map((c) => c.section.toLowerCase())));
  const map = new Map<string, Vec3>();
  const radius = 2.7;

  uniqueSections.forEach((sec, idx) => {
    const angle = (idx / Math.max(1, uniqueSections.length)) * Math.PI * 2;
    const y = Math.sin(angle * 2) * 0.45;
    map.set(sec, [Math.cos(angle) * radius, y, Math.sin(angle) * radius]);
  });

  return map;
}

export function computeChunkNodePositions(chunks: ResumeChunk[]): Map<string, Vec3> {
  const map = new Map<string, Vec3>();
  const radius = 3.0;

  chunks.forEach((chunk, idx) => {
    const angle = (idx / Math.max(1, chunks.length)) * Math.PI * 2;
    const y = ((idx % 3) - 1) * 0.65;
    map.set(chunk.chunkId, [Math.cos(angle) * radius, y, Math.sin(angle) * radius]);
  });

  return map;
}

export function computeJobPositions(matches: JobMatch[]): Map<string, Vec3> {
  const map = new Map<string, Vec3>();
  if (matches.length === 0) return map;

  const scores = matches.map((m) => m.score);
  const minScore = Math.min(...scores);
  const maxScore = Math.max(...scores);
  const span = Math.max(0.05, maxScore - minScore);

  matches.forEach((job, idx) => {
    // Higher score -> closer to core (radius 5.0..10.5)
    const normalized = (job.score - minScore) / span;
    const radius = 5.0 + (1 - normalized) * 5.2;
    const angle = (idx / matches.length) * Math.PI * 2 + 0.35;
    const y = ((idx % 2 === 0 ? 1 : -1) * (0.6 + (idx % 3) * 0.55));
    map.set(job.jobId, [Math.cos(angle) * radius, y, Math.sin(angle) * radius]);
  });

  return map;
}
