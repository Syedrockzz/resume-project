import { useEffect, useRef, useState } from 'react';
import { apiClient } from '../../api/client';
import type { BuildResumeProject, UploadResumeResponse } from '../../types/api';

interface ProjectDraft extends BuildResumeProject {
  id: number;
}

interface BuildResumeFormProps {
  onBuilt: (response: UploadResumeResponse) => void;
}

const JOB_ROLE_SUGGESTIONS = [
  'Backend Developer (.NET)',
  'Full Stack Developer (React + .NET)',
  'Frontend Developer (React)',
  'Python Backend Developer',
  'AI Engineer - RAG',
  'Agentic AI Engineer',
  'ML Engineer - NLP',
  'Data Analyst',
  'Data Scientist',
  'DevOps Engineer',
  'Platform Engineer',
  'QA Automation Engineer',
  'Software Engineer - Document Processing',
  'Cloud Solutions Engineer (Azure)',
  'Database Developer',
  'Mobile App Developer (Flutter)',
];

export function BuildResumeForm({ onBuilt }: BuildResumeFormProps) {
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [city, setCity] = useState('');
  const [linkedIn, setLinkedIn] = useState('');
  const [github, setGithub] = useState('');
  const [targetRole, setTargetRole] = useState('');
  const [experienceLevel, setExperienceLevel] = useState('Student or fresher');
  const [currentOrLatestJob, setCurrentOrLatestJob] = useState('');
  const [degreeAndField, setDegreeAndField] = useState('');
  const [college, setCollege] = useState('');
  const [graduationYear, setGraduationYear] = useState('');
  const [skills, setSkills] = useState('');
  const [projects, setProjects] = useState<ProjectDraft[]>([]);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const nameRef = useRef<HTMLInputElement>(null);
  const roleRef = useRef<HTMLInputElement>(null);
  const degRef = useRef<HTMLInputElement>(null);
  const skillsRef = useRef<HTMLTextAreaElement>(null);
  const projectCounter = useRef(0);
  const lastAddedProjectRef = useRef<HTMLInputElement>(null);
  const shouldFocusNewProject = useRef(false);

  useEffect(() => {
    if (shouldFocusNewProject.current) {
      shouldFocusNewProject.current = false;
      lastAddedProjectRef.current?.focus();
    }
  }, [projects.length]);

  const handleAddProject = () => {
    projectCounter.current += 1;
    shouldFocusNewProject.current = true;
    setProjects((prev) => [
      ...prev,
      { id: projectCounter.current, name: '', toolsUsed: '', description: '' },
    ]);
  };

  const handleRemoveProject = (id: number) => {
    setProjects((prev) => prev.filter((p) => p.id !== id));
  };

  const handleUpdateProject = (id: number, field: keyof BuildResumeProject, value: string) => {
    setProjects((prev) => prev.map((p) => (p.id === id ? { ...p, [field]: value } : p)));
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');

    const requiredChecks: Array<{
      value: string;
      message: string;
      ref: React.RefObject<HTMLInputElement | HTMLTextAreaElement | null>;
    }> = [
      { value: fullName, message: 'Add your name to continue.', ref: nameRef },
      { value: targetRole, message: 'Add a target role to continue.', ref: roleRef },
      { value: degreeAndField, message: 'Add your degree to continue.', ref: degRef },
      { value: skills, message: 'Add at least one skill to continue.', ref: skillsRef },
    ];

    const missing = requiredChecks.find((item) => !item.value.trim());
    if (missing) {
      setError(missing.message);
      missing.ref.current?.focus();
      return;
    }

    const skillList = skills
      .split(',')
      .map((s) => s.trim())
      .filter(Boolean);
    if (skillList.length === 0) {
      setError('Add at least one skill to continue.');
      skillsRef.current?.focus();
      return;
    }

    setSubmitting(true);
    try {
      const response = await apiClient.buildResume({
        fullName: fullName.trim(),
        email: email.trim() || undefined,
        phone: phone.trim() || undefined,
        city: city.trim() || undefined,
        linkedIn: linkedIn.trim() || undefined,
        gitHubOrPortfolio: github.trim() || undefined,
        targetRole: targetRole.trim(),
        experienceLevel,
        currentOrLatestJob: currentOrLatestJob.trim() || undefined,
        degreeAndField: degreeAndField.trim(),
        college: college.trim() || undefined,
        graduationYear: graduationYear.trim() || undefined,
        skills: skillList.join(', '),
        projects: projects
          .filter((p) => p.name.trim() || p.description.trim())
          .map(({ name, toolsUsed, description }) => ({
            name: name.trim(),
            toolsUsed: toolsUsed.trim(),
            description: description.trim(),
          })),
      });
      onBuilt(response);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Could not build resume sections.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <form onSubmit={(e) => void handleSubmit(e)} noValidate className="grid max-w-[520px] gap-6">
      <fieldset className="m-0 grid gap-3 border-0 p-0">
        <legend className="mb-2 p-0 text-[1.05rem] font-bold text-cosmos-ink">About you</legend>
        <div className="grid gap-1.5">
          <label htmlFor="builder-name" className="text-[0.92rem] text-cosmos-muted">
            Full name
          </label>
          <input
            ref={nameRef}
            id="builder-name"
            required
            autoComplete="name"
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink"
          />
        </div>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <div className="grid gap-1.5">
            <label htmlFor="builder-email" className="text-[0.92rem] text-cosmos-muted">
              Email (optional)
            </label>
            <input
              id="builder-email"
              type="email"
              autoComplete="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink"
            />
          </div>
          <div className="grid gap-1.5">
            <label htmlFor="builder-city" className="text-[0.92rem] text-cosmos-muted">
              City (optional)
            </label>
            <input
              id="builder-city"
              autoComplete="address-level2"
              value={city}
              onChange={(e) => setCity(e.target.value)}
              className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink"
            />
          </div>
        </div>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <div className="grid gap-1.5">
            <label htmlFor="builder-phone" className="text-[0.92rem] text-cosmos-muted">Phone (optional)</label>
            <input id="builder-phone" autoComplete="tel" value={phone} onChange={(e) => setPhone(e.target.value)}
              className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink" />
          </div>
          <div className="grid gap-1.5">
            <label htmlFor="builder-linkedin" className="text-[0.92rem] text-cosmos-muted">LinkedIn (optional)</label>
            <input id="builder-linkedin" value={linkedIn} onChange={(e) => setLinkedIn(e.target.value)}
              className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink" />
          </div>
        </div>
        <div className="grid gap-1.5">
          <label htmlFor="builder-github" className="text-[0.92rem] text-cosmos-muted">GitHub or portfolio (optional)</label>
          <input id="builder-github" value={github} onChange={(e) => setGithub(e.target.value)}
            className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink" />
        </div>
      </fieldset>

      <fieldset className="m-0 grid gap-3 border-0 p-0">
        <legend className="mb-2 p-0 text-[1.05rem] font-bold text-cosmos-ink">The job you want</legend>
        <div className="grid gap-1.5">
          <label htmlFor="builder-role" className="text-[0.92rem] text-cosmos-muted">
            Target role
          </label>
          <input
            ref={roleRef}
            id="builder-role"
            list="target-role-suggestions"
            placeholder="For example, Backend Developer (.NET)"
            required
            value={targetRole}
            onChange={(e) => setTargetRole(e.target.value)}
            className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink placeholder:text-cosmos-muted/60"
          />
          <datalist id="target-role-suggestions">
            {JOB_ROLE_SUGGESTIONS.map((role) => (
              <option key={role} value={role} />
            ))}
          </datalist>
        </div>
        <div className="grid gap-1.5">
          <label htmlFor="builder-level" className="text-[0.92rem] text-cosmos-muted">
            Experience
          </label>
          <select
            id="builder-level"
            value={experienceLevel}
            onChange={(e) => setExperienceLevel(e.target.value)}
            className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink"
          >
            <option value="Student or fresher">Student or fresher</option>
            <option value="1 to 3 years">1 to 3 years</option>
            <option value="3 to 5 years">3 to 5 years</option>
          </select>
        </div>
        <div className="grid gap-1.5">
          <label htmlFor="builder-job" className="text-[0.92rem] text-cosmos-muted">
            Current or latest job (optional)
          </label>
          <input
            id="builder-job"
            placeholder="Role, company"
            value={currentOrLatestJob}
            onChange={(e) => setCurrentOrLatestJob(e.target.value)}
            className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink placeholder:text-cosmos-muted/60"
          />
        </div>
      </fieldset>

      <fieldset className="m-0 grid gap-3 border-0 p-0">
        <legend className="mb-2 p-0 text-[1.05rem] font-bold text-cosmos-ink">Education and skills</legend>
        <div className="grid gap-1.5">
          <label htmlFor="builder-deg" className="text-[0.92rem] text-cosmos-muted">
            Degree and field
          </label>
          <input
            ref={degRef}
            id="builder-deg"
            placeholder="B.Tech, Artificial Intelligence and Data Science"
            required
            value={degreeAndField}
            onChange={(e) => setDegreeAndField(e.target.value)}
            className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink placeholder:text-cosmos-muted/60"
          />
        </div>
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <div className="grid gap-1.5">
            <label htmlFor="builder-college" className="text-[0.92rem] text-cosmos-muted">
              College (optional)
            </label>
            <input
              id="builder-college"
              value={college}
              onChange={(e) => setCollege(e.target.value)}
              className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink"
            />
          </div>
          <div className="grid gap-1.5">
            <label htmlFor="builder-year" className="text-[0.92rem] text-cosmos-muted">
              Graduation year (optional)
            </label>
            <input
              id="builder-year"
              inputMode="numeric"
              maxLength={4}
              value={graduationYear}
              onChange={(e) => setGraduationYear(e.target.value)}
              className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink"
            />
          </div>
        </div>
        <div className="grid gap-1.5">
          <label htmlFor="builder-skills" className="text-[0.92rem] text-cosmos-muted">
            Skills, separated by commas
          </label>
          <textarea
            ref={skillsRef}
            id="builder-skills"
            rows={3}
            placeholder="C#, Python, SQL, React"
            required
            value={skills}
            onChange={(e) => setSkills(e.target.value)}
            className="min-h-[84px] w-full resize-y rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2.5 text-cosmos-ink placeholder:text-cosmos-muted/60"
          />
        </div>
      </fieldset>

      <fieldset className="m-0 grid gap-3 border-0 p-0">
        <legend className="mb-2 p-0 text-[1.05rem] font-bold text-cosmos-ink">Projects (optional)</legend>

        {projects.length === 0 ? (
          <p className="m-0 text-sm text-cosmos-muted">
            No projects yet? That’s fine. We’ll build your resume without them, and you can add them later.
          </p>
        ) : (
          <div className="grid gap-3">
            {projects.map((proj, idx) => (
              <div
                key={proj.id}
                className="grid gap-2.5 rounded-xl border border-cosmos-line bg-cosmos-900/60 p-3.5"
              >
                <div className="flex items-center justify-between">
                  <strong className="text-sm text-cosmos-ink">Project {idx + 1}</strong>
                  <button
                    type="button"
                    onClick={() => handleRemoveProject(proj.id)}
                    className="cursor-pointer border-0 bg-transparent p-0 text-sm text-cosmos-glow underline"
                  >
                    Remove
                  </button>
                </div>
                <div className="grid gap-1">
                  <label htmlFor={`pn-${proj.id}`} className="text-xs text-cosmos-muted">
                    Project name
                  </label>
                  <input
                    ref={idx === projects.length - 1 ? lastAddedProjectRef : undefined}
                    id={`pn-${proj.id}`}
                    value={proj.name}
                    onChange={(e) => handleUpdateProject(proj.id, 'name', e.target.value)}
                    className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2 text-sm text-cosmos-ink"
                  />
                </div>
                <div className="grid gap-1">
                  <label htmlFor={`pt-${proj.id}`} className="text-xs text-cosmos-muted">
                    Tools used
                  </label>
                  <input
                    id={`pt-${proj.id}`}
                    placeholder="C#, .NET, PostgreSQL"
                    value={proj.toolsUsed}
                    onChange={(e) => handleUpdateProject(proj.id, 'toolsUsed', e.target.value)}
                    className="w-full rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2 text-sm text-cosmos-ink placeholder:text-cosmos-muted/60"
                  />
                </div>
                <div className="grid gap-1">
                  <label htmlFor={`pd-${proj.id}`} className="text-xs text-cosmos-muted">
                    What it does and what you built
                  </label>
                  <textarea
                    id={`pd-${proj.id}`}
                    rows={3}
                    value={proj.description}
                    onChange={(e) => handleUpdateProject(proj.id, 'description', e.target.value)}
                    className="min-h-[76px] w-full resize-y rounded-[9px] border border-cosmos-line bg-cosmos-900 px-3 py-2 text-sm text-cosmos-ink"
                  />
                </div>
              </div>
            ))}
          </div>
        )}

        <div>
          <button
            type="button"
            onClick={handleAddProject}
            className="cursor-pointer border-0 bg-transparent p-0 text-sm text-cosmos-glow underline"
          >
            Add a project
          </button>
        </div>

        <p className="m-0 text-sm text-cosmos-muted">
          We use only what you enter. We never add skills or experience you didn’t give us.
        </p>
      </fieldset>

      <div>
        <button
          type="submit"
          disabled={submitting}
          className="inline-block rounded-[10px] bg-cosmos-star px-[22px] py-[13px] text-base font-bold text-[#241a00] transition hover:brightness-105 disabled:opacity-50"
        >
          {submitting ? 'Building & embedding sections...' : 'Review my sections'}
        </button>
      </div>

      <p role="alert" className="m-0 min-h-[1.4em] text-sm text-[#ffb4b4]">
        {error}
      </p>
    </form>
  );
}
