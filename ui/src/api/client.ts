import type {
  BuildResumeRequest,
  HealthResponse,
  ImportJobsResponse,
  JobMatchResponse,
  ProjectSubmission,
  ResumeChunk,
  TailorResumeRequest,
  TailoredResumeResponse,
  UploadResumeResponse,
} from '../types/api';

const API_BASE = import.meta.env.VITE_API_URL ?? '/api';

async function requestJson<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${API_BASE}${path}`, {
    ...init,
    headers: {
      'Content-Type': 'application/json',
      ...(init?.headers ?? {}),
    },
  });

  if (!response.ok) {
    let message = `Request failed (${response.status})`;
    try {
      const data = (await response.json()) as { error?: string; title?: string };
      message = data.error ?? data.title ?? message;
    } catch {
      // ignore json parse errors
    }
    throw new Error(message);
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

export const apiClient = {
  getHealth: () => requestJson<HealthResponse>('/health'),

  importJobs: () =>
    requestJson<ImportJobsResponse>('/jobs/import', {
      method: 'POST',
    }),

  uploadResume: (file: File, onProgress?: (pct: number) => void): Promise<UploadResumeResponse> =>
    new Promise((resolve, reject) => {
      const formData = new FormData();
      formData.append('file', file);

      const xhr = new XMLHttpRequest();
      xhr.open('POST', `${API_BASE}/resume`);

      xhr.upload.onprogress = (event) => {
        if (event.lengthComputable && onProgress) {
          // Upload represents 0..60%; server parsing & embedding represents 60..100%.
          const pct = Math.round((event.loaded / event.total) * 60);
          onProgress(pct);
        }
      };

      xhr.onload = () => {
        if (xhr.status >= 200 && xhr.status < 300) {
          onProgress?.(100);
          try {
            resolve(JSON.parse(xhr.responseText) as UploadResumeResponse);
          } catch {
            reject(new Error('Invalid JSON response from server.'));
          }
        } else {
          try {
            const parsed = JSON.parse(xhr.responseText) as { error?: string };
            reject(new Error(parsed.error ?? `Upload failed (${xhr.status})`));
          } catch {
            reject(new Error(`Upload failed (${xhr.status})`));
          }
        }
      };

      xhr.onerror = () => reject(new Error('Network error while uploading resume. Check that the API is running.'));
      xhr.send(formData);
    }),

  getResumeChunks: (resumeId: string) => requestJson<ResumeChunk[]>(`/resume/${resumeId}/chunks`),

  buildResume: (body: BuildResumeRequest) =>
    requestJson<UploadResumeResponse>('/resume/build', {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  updateChunkSection: (resumeId: string, chunkId: string, section: string) =>
    requestJson<void>(`/resume/${resumeId}/chunks/${chunkId}`, {
      method: 'PATCH',
      body: JSON.stringify({ section }),
    }),

  addProject: (resumeId: string, project: ProjectSubmission) =>
    requestJson<ResumeChunk>(`/resume/${resumeId}/projects`, {
      method: 'POST',
      body: JSON.stringify(project),
    }),

  deleteResume: (resumeId: string) =>
    requestJson<void>(`/resume/${resumeId}`, {
      method: 'DELETE',
    }),

  matchJobs: (params: {
    resumeId: string;
    top?: number;
    location?: string;
    experienceLevel?: string;
  }) => {
    const query = new URLSearchParams({
      resumeId: params.resumeId,
      top: String(params.top ?? 10),
    });
    if (params.location) query.set('location', params.location);
    if (params.experienceLevel) query.set('experienceLevel', params.experienceLevel);
    return requestJson<JobMatchResponse>(`/jobs/match?${query.toString()}`);
  },

  tailorResume: (body: TailorResumeRequest) =>
    requestJson<TailoredResumeResponse>('/resume/tailor', {
      method: 'POST',
      body: JSON.stringify(body),
    }),

  exportTailoredPdf: async (tailored: TailoredResumeResponse): Promise<Blob> => {
    const response = await fetch(`${API_BASE}/resume/tailor/pdf`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(tailored),
    });
    if (!response.ok) {
      throw new Error(`PDF export failed (${response.status})`);
    }
    return response.blob();
  },
};
