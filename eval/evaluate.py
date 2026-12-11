#!/usr/bin/env python3
"""
Step 14 Evaluation Harness for ResumeRag.
Uploads each test resume in eval/ground_truth.json, calls GET /jobs/match?top=5&includeExplanations=false,
and computes Hit Rate @ 5 (fraction of resumes where at least one hand-marked relevant job appears in top 5)
plus Recall @ 5.
"""

import json
import sys
import urllib.error
import urllib.request
from pathlib import Path
from uuid import uuid4

API_BASE = sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5000"
EVAL_DIR = Path(__file__).resolve().parent


def upload_resume(file_path: Path) -> str:
    boundary = f"----ResumeRagBoundary{uuid4().hex}"
    content = file_path.read_bytes()
    body = (
        f"--{boundary}\r\n"
        f'Content-Disposition: form-data; name="file"; filename="{file_path.name}"\r\n'
        f"Content-Type: text/plain\r\n\r\n"
    ).encode("utf-8") + content + f"\r\n--{boundary}--\r\n".encode("utf-8")

    req = urllib.request.Request(
        f"{API_BASE}/resume",
        data=body,
        method="POST",
        headers={"Content-Type": f"multipart/form-data; boundary={boundary}"},
    )
    with urllib.request.urlopen(req, timeout=120) as resp:
        data = json.loads(resp.read().decode("utf-8"))
        return data["resumeId"]


def match_top_k(resume_id: str, k: int = 5) -> list[str]:
    url = f"{API_BASE}/jobs/match?resumeId={resume_id}&top={k}&includeExplanations=false"
    with urllib.request.urlopen(url, timeout=120) as resp:
        data = json.loads(resp.read().decode("utf-8"))
        return [m["jobId"] for m in data["matches"]]


def delete_resume(resume_id: str) -> None:
    req = urllib.request.Request(f"{API_BASE}/resume/{resume_id}", method="DELETE")
    try:
        urllib.request.urlopen(req, timeout=30).close()
    except urllib.error.URLError:
        pass


def main() -> None:
    cases = json.loads((EVAL_DIR / "ground_truth.json").read_text(encoding="utf-8"))
    hits = 0
    recalls: list[float] = []

    print(f"Running ResumeRag evaluation against {API_BASE} ({len(cases)} test resumes)\n")
    for case in cases:
        resume_path = EVAL_DIR / case["resumeFile"]
        expected = set(case["relevantJobIds"])
        resume_id = upload_resume(resume_path)
        try:
            top5 = match_top_k(resume_id, k=5)
        finally:
            delete_resume(resume_id)

        matched = expected.intersection(top5)
        hit = len(matched) > 0
        recall = len(matched) / len(expected) if expected else 0.0
        if hit:
            hits += 1
        recalls.append(recall)

        print(f"- {case['profile']:44s} | Hit@5: {'YES' if hit else 'NO ':3s} | Top5: {top5} | Matched: {sorted(matched)}")

    hit_rate = (hits / len(cases)) * 100 if cases else 0.0
    avg_recall = (sum(recalls) / len(recalls)) * 100 if recalls else 0.0
    print(f"\nSummary: Hit Rate @ 5 = {hit_rate:.1f}% ({hits}/{len(cases)}), Mean Recall @ 5 = {avg_recall:.1f}%")


if __name__ == "__main__":
    main()
