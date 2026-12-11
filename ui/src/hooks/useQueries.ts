import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiClient } from '../api/client';
import type { ProjectSubmission, TailorResumeRequest } from '../types/api';

export function useHealth() {
  return useQuery({
    queryKey: ['health'],
    queryFn: apiClient.getHealth,
    refetchInterval: 15000,
    retry: 1,
  });
}

export function useImportJobs() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: apiClient.importJobs,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['health'] });
      queryClient.invalidateQueries({ queryKey: ['matches'] });
    },
  });
}

export function useResumeChunks(resumeId: string | null) {
  return useQuery({
    queryKey: ['resumeChunks', resumeId],
    queryFn: () => apiClient.getResumeChunks(resumeId!),
    enabled: Boolean(resumeId),
  });
}

export function useUpdateChunkSection(resumeId: string | null) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ chunkId, section }: { chunkId: string; section: string }) =>
      apiClient.updateChunkSection(resumeId!, chunkId, section),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['resumeChunks', resumeId] });
      queryClient.invalidateQueries({ queryKey: ['matches', resumeId] });
    },
  });
}

export function useAddProject(resumeId: string | null) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (project: ProjectSubmission) => apiClient.addProject(resumeId!, project),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['resumeChunks', resumeId] });
      queryClient.invalidateQueries({ queryKey: ['matches', resumeId] });
    },
  });
}

export function useMatches(params: {
  resumeId: string | null;
  top?: number;
  location?: string;
  experienceLevel?: string;
}) {
  return useQuery({
    queryKey: ['matches', params.resumeId, params.top ?? 10, params.location ?? '', params.experienceLevel ?? ''],
    queryFn: () =>
      apiClient.matchJobs({
        resumeId: params.resumeId!,
        top: params.top ?? 10,
        location: params.location || undefined,
        experienceLevel: params.experienceLevel || undefined,
      }),
    enabled: Boolean(params.resumeId),
    staleTime: 60_000,
  });
}

export function useTailorResume() {
  return useMutation({
    mutationFn: (request: TailorResumeRequest) => apiClient.tailorResume(request),
  });
}

export function usePrefersReducedMotion(): boolean {
  const [reduced, setReduced] = useState(() =>
    typeof window !== 'undefined' ? window.matchMedia('(prefers-reduced-motion: reduce)').matches : false
  );

  useEffect(() => {
    const media = window.matchMedia('(prefers-reduced-motion: reduce)');
    const listener = (e: MediaQueryListEvent) => setReduced(e.matches);
    media.addEventListener('change', listener);
    return () => media.removeEventListener('change', listener);
  }, []);

  return reduced;
}

export function useIsNarrowScreen(breakpoint = 768): boolean {
  const [narrow, setNarrow] = useState(() =>
    typeof window !== 'undefined' ? window.innerWidth < breakpoint : false
  );

  useEffect(() => {
    const onResize = () => setNarrow(window.innerWidth < breakpoint);
    window.addEventListener('resize', onResize);
    return () => window.removeEventListener('resize', onResize);
  }, [breakpoint]);

  return narrow;
}
