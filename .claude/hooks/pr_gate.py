"""PreToolUse hook: `gh pr create` only runs after every build and test suite passes."""
import json
import os
import re
import subprocess

from shell_commands import block, commands, git, in_this_project, read_input

SOLUTION = "Allocatr.slnx"
WITHOUT_DOCKER = ["--filter", "FullyQualifiedName!~IntegrationTests"]
OUTPUT_LINES = 60


def pr_directories(text, cwd):
    return [directory for words, directory in commands(text, cwd) if words[:3] == ["gh", "pr", "create"]]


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
    if not re.search(r"\bgh\s+pr\s+create\b", text):
        return
    try:
        directories = pr_directories(text, cwd)
    except ValueError:
        block("PR blocked: couldn't parse this command. Run `gh pr create` on its own, with --body-file.")
    if None in directories:
        block("PR blocked: couldn't tell which worktree this runs in. Use a literal path in `cd`.")
    roots = {git(d, "rev-parse", "--show-toplevel") for d in directories if in_this_project(d)}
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
