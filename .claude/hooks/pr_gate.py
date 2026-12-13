"""PreToolUse hook: `gh pr create` only runs after every build and test suite passes."""
import json
import os
import re
import subprocess

from shell_commands import block, commands, git, in_this_project, read_input

SOLUTION = "Allocatr.slnx"
WITHOUT_DOCKER = ["--filter", "FullyQualifiedName!~IntegrationTests"]
OUTPUT_LINES = 60


def option(words, *names):
    """Value of `--name value`, `--name=value`, `-n value` or `-nvalue`, or None."""
    for i, word in enumerate(words):
        if word in names:
            return words[i + 1] if i + 1 < len(words) else None
        for name in names:
            prefix = name + "=" if name.startswith("--") else name
            if word.startswith(prefix):
                return word.removeprefix(prefix).removeprefix("=")
    return None


def creates_pr(words):
    if words[0] != "gh" or "--help" in words or "-h" in words:
        return False
    words = words[1:]
    while words and words[0].startswith("-"):  # gh -R owner/repo pr create
        words = words[2:] if words[0] in ("-R", "--repo") else words[1:]
    return words[:1] == ["pr"] and words[1:2] in (["create"], ["new"])


def checkout_of(head, directory):
    """Worktree that has the PR's head branch checked out, or None."""
    if head is None:
        return git(directory, "rev-parse", "--show-toplevel")
    branch = head.split(":")[-1]
    worktree = None
    for line in (git(directory, "worktree", "list", "--porcelain") or "").splitlines():
        if line.startswith("worktree "):
            worktree = line.removeprefix("worktree ")
        elif line == f"branch refs/heads/{branch}":
            return worktree
    return None


def docker_available():
    try:
        return subprocess.run(["docker", "info"], capture_output=True, timeout=30).returncode == 0
    except (OSError, subprocess.TimeoutExpired):
        return False


def suites(root, docker):
    backend = os.path.join(root, "src", "backend")
    frontend = os.path.join(root, "src", "frontend")
    yield backend, ["dotnet", "build", SOLUTION, "-warnaserror"]
    yield backend, ["dotnet", "test", SOLUTION, "--no-build", *([] if docker else WITHOUT_DOCKER)]
    if not os.path.isdir(os.path.join(frontend, "node_modules")):
        yield frontend, ["npm", "ci"]
    yield frontend, ["npm", "run", "build"]
    yield frontend, ["npm", "test", "--", "--watch=false"]


def run_suites(root, docker):
    for directory, command in suites(root, docker):
        try:
            result = subprocess.run(
                command, cwd=directory, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT
            )
        except OSError as error:
            block(f"PR blocked: couldn't run `{' '.join(command)}` in {directory}: {error}")
        if result.returncode != 0:
            tail = "\n".join(result.stdout.splitlines()[-OUTPUT_LINES:])
            block(f"PR blocked: `{' '.join(command)}` failed in {directory}.\n\n{tail}")


def main():
    text, cwd = read_input()
    if not re.search(r"\bgh\b.*\bpr\b.*\b(create|new)\b", text, re.S):
        return
    try:
        created = [(words, directory) for words, directory in commands(text, cwd) if creates_pr(words)]
    except ValueError:
        block("PR blocked: couldn't parse this command. Run `gh pr create` on its own, with --body-file.")
    roots = set()
    for words, directory in created:
        if directory is None:
            block("PR blocked: couldn't tell which worktree this runs in. Use a literal path in `cd`.")
        if not in_this_project(directory):
            continue
        head = option(words, "--head", "-H")
        root = checkout_of(head, directory)
        if root is None:
            block(f"PR blocked: `{head}` isn't checked out in any worktree, so it can't be tested.")
        roots.add(root)
    if not roots:
        return

    docker = docker_available()
    for root in roots:
        run_suites(root, docker)
    if not docker:
        print(json.dumps({"hookSpecificOutput": {
            "hookEventName": "PreToolUse",
            "additionalContext": "Docker isn't running, so the integration tests were skipped. "
                                 "Say so in the PR description.",
        }}))


if __name__ == "__main__":
    main()
