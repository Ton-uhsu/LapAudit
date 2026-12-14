"""Read-only Greenworld docs layout check. Python 3.10+ and Git."""
import argparse
from pathlib import Path
import posixpath
from urllib.parse import unquote
import re
import subprocess
import sys

ENTRIES = {
    "00-documentation-index.md", "01-requirements.md",
    "02-project-roadmap.md", "03-solution-design.md",
}
CATEGORIES = {"contracts", "designs", "decisions", "guides", "roadmap",
              "review", "task-archive", "archive"}
ROOT_FILES = {"README.md", "AGENTS.md", "CLAUDE.md", "HANDBOOK.md",
              "TASKS.md", "CHANGELOG.md", "CONTRIBUTING.md", "SECURITY.md",
              "LICENSE.md", "CODE_OF_CONDUCT.md"}
COMPONENTS = {"scada-app", "scada-api", "site-portal-app",
              "site-portal-api", "gateway-firmware", "telemetry-adapter"}
API = {"scada-api", "site-portal-api"}
LOCAL_READMES = {
    "scada-api": {"app/adapters/modelinspector/testdata/README.md"},
    "site-portal-api": {"k6/README.md", "migrations/README.md"},
    "scada-app": {"public/assets/" + name + "/README.md" for name in
                  ("environments", "materials", "site-surroundings")},
    "document-plan": {"sequence-diagram/00-README.md"},
}
SLUG = r"[a-z0-9]+(?:-[a-z0-9]+)*"
TEST_DOCS = {"README.md", "procedure.md", "results.md"}
FIRMWARE_FIXED = {
    "docs/roadmap/phase-04-test-validation/" + path for path in (
        "contract-tests/README.md", "contract-tests/procedure.md",
        "task-015-integration-smoke-tests/README.md",
    )
}


def git(root, *args):
    data = subprocess.check_output(["git", "-C", str(root), *args])
    return {x.decode("utf-8") for x in data.split(b"\0") if x}


def working_files(root):
    paths = git(root, "ls-files", "-z", "--cached", "--others", "--exclude-standard")
    return paths - git(root, "ls-files", "-z", "--deleted")


def issues(files, repo):
    problems = set()
    required = {"docs/" + name for name in ENTRIES}
    required.update({"AGENTS.md", ".agent/docs-policy.md", ".agent/check_docs.py"})
    if repo == "gateway-firmware":
        required.update(FIRMWARE_FIXED)
    tests = set()
    phases = set()
    for path in files:
        if repo == "gateway-firmware" and path in FIRMWARE_FIXED:
            continue
        parts = path.split("/")
        md = path.lower().endswith((".md", ".mdx", ".markdown"))
        if parts[0] != "docs":
            if not md or path in ROOT_FILES or path in LOCAL_READMES.get(repo, ()):
                continue
            if path == ".agent/docs-policy.md" or parts[0] in {".claude", ".github", ".gitlab"}:
                continue
            if repo == "gateway-firmware" and parts[0] in {"hmi-firmware", "mock", "firmware"}:
                continue
            if repo == "document-plan" and parts[0] in {"migration", "wwtp_wiki", "performance-tests"}:
                continue
            if repo in API and parts[0] == "integration":
                continue
            problems.add(("outside-docs", path))
            continue
        if len(parts) == 2:
            if parts[1] not in ENTRIES:
                problems.add(("docs-root", path))
            continue
        folder, rest = parts[1], parts[2:]
        if folder in {"sql", "openapi"} and repo in API and not md:
            continue
        if folder not in CATEGORIES:
            problems.add(("unknown-folder", path))
            continue
        if folder == "review":
            if not (re.fullmatch(r"mr-review![1-9]\d*\.md", "/".join(rest))
                    or re.fullmatch(r"evidence/mr-[1-9]\d*/.+", "/".join(rest))):
                problems.add(("review-path", path))
        if folder == "decisions" and md:
            if not re.fullmatch(rf"ADR-\d{{3,}}-{SLUG}\.md", "/".join(rest)):
                problems.add(("adr-name", path))
        if folder == "task-archive" and not re.fullmatch(r"\d{4}-(0[1-9]|1[0-2])\.md", "/".join(rest)):
            problems.add(("task-archive", path))
        if folder != "roadmap" or rest == ["README.md"]:
            continue
        if repo == "document-plan" and rest[0] in COMPONENTS | {"integration"}:
            rest = rest[1:]
            if rest == ["README.md"]:
                continue
        if len(rest) >= 2 and re.fullmatch(rf"phase-\d{{2}}-{SLUG}", rest[0]):
            phases.add("/".join(parts[:len(parts)-len(rest)+1]))
            rest = rest[1:]
            if rest == ["README.md"] or re.fullmatch(rf"task-\d{{3,}}-{SLUG}\.md", "/".join(rest)):
                continue
            if len(rest) > 1 and rest[0] == "assets" and not md:
                continue
        elif not (repo == "document-plan" and parts[2] == "integration"):
            problems.add(("phase-path", path))
            continue
        if len(rest) >= 2 and re.fullmatch(rf"test-\d{{3,}}-{SLUG}", rest[0]):
            tests.add("/".join(parts[:len(parts)-len(rest)+1]))
            if "/".join(rest[1:]) in TEST_DOCS or (len(rest) > 2 and rest[1] == "evidence"):
                continue
        problems.add(("task-or-test-path", path))
    required.update(p + "/README.md" for p in phases)
    required.update(p + "/" + name for p in tests for name in TEST_DOCS)
    problems.update(("missing", path) for path in required - files)
    return problems


def document_checks(root, files):
    """Validate local Markdown links against the files a clean checkout will have."""
    problems = set()
    for path in sorted(files):
        if not path.lower().endswith(".md") or path.startswith(".claude/"):
            continue
        source = root / path
        if source.is_symlink() or not source.is_file():
            continue
        text = source.read_text(encoding="utf-8-sig")
        if path in {"AGENTS.md", "CLAUDE.md"} and ".agent/docs-policy.md" not in text:
            problems.add(("missing-policy-link", path))
        if path == "docs/00-documentation-index.md":
            for entry in ENTRIES - {"00-documentation-index.md"}:
                if entry not in text:
                    problems.add(("missing-entry-link", entry))
        if path.startswith("docs/") and not text.strip():
            problems.add(("empty-document", path))
        fence = None
        for number, line in enumerate(text.splitlines(), 1):
            marker = re.match(r"^ {0,3}(`{3,}|~{3,})", line)
            if marker:
                if fence is None:
                    fence = marker[1]
                elif line.strip().rstrip(fence[0]) == "" and len(marker[1]) >= len(fence):
                    fence = None
                continue
            if fence:
                continue
            for match in re.finditer(r"\]\((<[^>]+>|[^)]+)\)", line):
                href = match[1].split(' "')[0].split(" '")[0].strip("<> ")
                target = unquote(re.split("[?#]", href, maxsplit=1)[0])
                if not target.lower().endswith(".md") or re.match(r"^(?:/|[a-zA-Z][a-zA-Z0-9+.-]*:)", target):
                    continue
                dest = posixpath.normpath(posixpath.join(posixpath.dirname(path), target))
                if not dest.startswith("../") and dest not in files:
                    problems.add(("missing-local-link", f"{path}:{number} -> {target}"))
    return problems


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=Path.cwd(), help="checkout root")
    parser.add_argument("--name", choices=sorted(COMPONENTS | {"document-plan"}))
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--base", help="only fail on issues introduced since a Git revision")
    mode.add_argument("--strict", action="store_true", help="check layout and same-repo Markdown links")
    parser.add_argument("--summary", action="store_true")
    args = parser.parse_args()
    root = args.repo.resolve()
    name = args.name or root.name
    if name not in COMPONENTS | {"document-plan"} or not (root / ".git").exists():
        parser.error("Select a checkout root. Use --name for a renamed checkout.")
    files = working_files(root)
    current = issues(files, name)
    if args.strict:
        current.update(document_checks(root, files))
    reported = current
    if args.base:
        ref = subprocess.check_output(
            ["git", "-C", str(root), "rev-parse", "--verify", "--end-of-options", args.base+"^{commit}"],
            text=True).strip()
        reported = current - issues(git(root, "ls-tree", "-r", "-z", "--name-only", ref), name)
    print(f"{name}: {len(current)} total, {len(reported)} in scope")
    if not args.summary:
        for code, path in sorted(reported):
            print(f"{code:20} {path}")
    return int(bool(reported) and bool(args.strict or args.base))


if __name__ == "__main__":
    sys.exit(main())
