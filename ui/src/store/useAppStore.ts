import { create } from 'zustand';

export type AppPage = 'upload' | 'sections' | 'matches' | 'tailor';
export type ViewMode = '3d' | 'list';

interface TailorPrefill {
  title: string;
  description: string;
}

interface AppState {
  resumeId: string | null;
  resumeFileName: string | null;
  activePage: AppPage;
  viewMode: ViewMode;
  selectedJobId: string | null;
  selectedChunkId: string | null;
  hoveredChunkId: string | null;
  hoveredSection: string | null;
  locationFilter: string;
  experienceFilter: string;
  reducedMotionOverride: boolean | null;
  tailorPrefill: TailorPrefill | null;

  setResume: (resumeId: string, fileName: string, navigateToSections?: boolean) => void;
  clearResume: () => void;
  setActivePage: (page: AppPage) => void;
  setViewMode: (mode: ViewMode) => void;
  setSelectedJobId: (jobId: string | null) => void;
  setSelectedChunkId: (chunkId: string | null) => void;
  setHoveredCitation: (chunkId: string | null, section: string | null) => void;
  setLocationFilter: (location: string) => void;
  setExperienceFilter: (level: string) => void;
  setReducedMotionOverride: (value: boolean | null) => void;
  openTailorForJob: (title: string, description: string) => void;
}

export const useAppStore = create<AppState>((set) => ({
  resumeId: null,
  resumeFileName: null,
  activePage: 'upload',
  viewMode: typeof window !== 'undefined' && window.innerWidth < 768 ? 'list' : '3d',
  selectedJobId: null,
  selectedChunkId: null,
  hoveredChunkId: null,
  hoveredSection: null,
  locationFilter: '',
  experienceFilter: '',
  reducedMotionOverride: null,
  tailorPrefill: null,

  setResume: (resumeId, fileName, navigateToSections = true) =>
    set((state) => ({
      resumeId,
      resumeFileName: fileName,
      selectedJobId: null,
      selectedChunkId: null,
      activePage: navigateToSections ? 'sections' : state.activePage,
    })),

  clearResume: () =>
    set({
      resumeId: null,
      resumeFileName: null,
      selectedJobId: null,
      selectedChunkId: null,
      hoveredChunkId: null,
      hoveredSection: null,
      activePage: 'upload',
    }),

  setActivePage: (activePage) => set({ activePage }),
  setViewMode: (viewMode) => set({ viewMode }),
  setSelectedJobId: (selectedJobId) => set({ selectedJobId }),
  setSelectedChunkId: (selectedChunkId) => set({ selectedChunkId }),
  setHoveredCitation: (hoveredChunkId, hoveredSection) => set({ hoveredChunkId, hoveredSection }),
  setLocationFilter: (locationFilter) => set({ locationFilter }),
  setExperienceFilter: (experienceFilter) => set({ experienceFilter }),
  setReducedMotionOverride: (reducedMotionOverride) => set({ reducedMotionOverride }),
  openTailorForJob: (title, description) =>
    set({
      tailorPrefill: { title, description },
      activePage: 'tailor',
    }),
}));
