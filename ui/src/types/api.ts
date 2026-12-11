export interface HealthResponse {
  status: string;
  databaseReady: boolean;
  jobCount: number;
  embeddingModel: string;
  chatModel: string;
  databaseError?: string | null;
}

export interface ImportJobsResponse {
  importedCount: number;
  sourcePath: string;
}

export interface ResumeChunk {
  chunkId: string;
  resumeId: string;
  section: string;
  chunkIndex: number;
  content: string;
}

export interface UploadResumeResponse {
  resumeId: string;
  fileName: string;
  chunkCount: number;
  chunks: ResumeChunk[];
}

export interface MatchEvidence {
  citation: number;
  chunkId: string;
  section: string;
  text: string;
  similarity: number;
}

export interface JobMatch {
  jobId: string;
  title: string;
  company: string;
  location: string;
  skills: string;
  description: string;
  experienceLevel: string;
  score: number;
  explanation: string;
  matchingEvidence: string[];
  gaps: string[];
  evidence: MatchEvidence[];
}

export interface JobMatchResponse {
  resumeId: string;
  matches: JobMatch[];
}

export interface ProjectSubmission {
  name: string;
  techStack: string;
  description: string;
  readmeText?: string;
}

export interface BuildResumeProject {
  name: string;
  toolsUsed: string;
  description: string;
}

export interface BuildResumeRequest {
  fullName: string;
  email?: string;
  phone?: string;
  city?: string;
  linkedIn?: string;
  gitHubOrPortfolio?: string;
  targetRole: string;
  experienceLevel: string;
  currentOrLatestJob?: string;
  degreeAndField: string;
  college?: string;
  graduationYear?: string;
  skills: string;
  projects: BuildResumeProject[];
}

export interface TailorResumeRequest {
  resumeId: string;
  jobDescription: string;
  targetTitle?: string;
  templateId?: 'classic-ats' | 'projects-first';
}

export interface ResumeHeader {
  name: string;
  email?: string | null;
  phone?: string | null;
  city?: string | null;
  linkedIn?: string | null;
  gitHubOrPortfolio?: string | null;
}

export interface ResumeExperienceEntry {
  title: string;
  organization: string;
  dates?: string | null;
  details: string[];
}

export interface ResumeEducationEntry {
  degree: string;
  institution: string;
  dates?: string | null;
}

export interface ResumeDocument {
  header: ResumeHeader;
  summary: string;
  skills: string[];
  experience: ResumeExperienceEntry[];
  projects: ResumeExperienceEntry[];
  education: ResumeEducationEntry[];
  templateId: 'classic-ats' | 'projects-first';
}

export interface TailoredBullet {
  text: string;
  citations: number[];
}

export interface TailoredSection {
  title: string;
  bullets: TailoredBullet[];
}

export interface TailoredResumeResponse {
  resumeId: string;
  targetTitle: string;
  summary: string;
  sections: TailoredSection[];
  sources: MatchEvidence[];
  document: ResumeDocument;
}
