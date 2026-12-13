"""PreToolUse hook: never commit to or push `main` directly."""
import re

from shell_commands import block, commands, git, in_this_project, read_input, resolve

PROTECTED = "main"
MESSAGE = (
    "Blocked: never commit to or push `main` directly. Create a worktree and branch "
    "(docs/ImplementationPlan.md, section 4) and open a PR."
)
CREATE_BRANCH = re.compile(r"(?:-[bBcC]|--create=?|--force-create=?|--orphan=?)(.*)")
PUSH_OPTIONS_WITH_VALUE = {"-o", "--push-option", "--repo", "--receive-pack", "--exec"}


def parse_git(words, directory):
    """Split `git [-C dir] [-c k=v] <subcommand> <args>` into (subcommand, args, directory)."""
    i = 1
    while i < len(words) and words[i].startswith("-"):
        if words[i] == "-C" and i + 1 < len(words):
            directory = resolve(directory, words[i + 1])
        i += 2 if words[i] in ("-C", "-c") else 1
    return (words[i] if i < len(words) else None), words[i + 1:], directory


def switched_branch(subcommand, args, directory):
    """Branch that a `git switch` / `git checkout` moves to, or None."""
    if subcommand not in ("switch", "checkout") or "--" in args:
        return None
    for i, arg in enumerate(args):
        created = CREATE_BRANCH.fullmatch(arg)
        if created:
            return created[1] or (args[i + 1] if i + 1 < len(args) else None)
    positional = [arg for arg in args if not arg.startswith("-")]
    if len(positional) != 1:
        return None
    name = positional[0]
    # `git checkout <name>` may also restore a file, so make sure it is a branch.
    if subcommand == "switch" or git(directory, "for-each-ref", f"refs/heads/{name}", f"refs/remotes/*/{name}"):
        return name
    return None


def pushes_protected(args, branch):
    if "--all" in args or "--mirror" in args or "--branches" in args:
        return True
    positional, skip = [], False
    for arg in args:
        if skip:
            skip = False
        elif arg in PUSH_OPTIONS_WITH_VALUE:
            skip = True
        elif not arg.startswith("-"):
            positional.append(arg)
    refspecs = positional[1:]  # the first one is the remote
    if not refspecs:
        return branch == PROTECTED
    destinations = [refspec.lstrip("+").split(":")[-1] for refspec in refspecs]
    return any(
        destination.removeprefix("refs/heads/") == PROTECTED
        or (destination in ("HEAD", "@") and branch == PROTECTED)
        for destination in destinations
    )


def violates(text, cwd):
    branches = {}  # directory -> branch after a switch earlier in the same command
    for words, directory in commands(text, cwd):
        if words[0] != "git":
            continue
        subcommand, args, directory = parse_git(words, directory)
        if not in_this_project(directory):
            continue
        root = git(directory, "rev-parse", "--show-toplevel")
        target = switched_branch(subcommand, args, directory)
        if target:
            branches[root] = target
            continue
        branch = branches.get(root) or git(directory, "branch", "--show-current")
        if subcommand == "commit" and branch == PROTECTED:
            return True
        if subcommand == "push" and pushes_protected(args, branch):
            return True
    return False


def main():
    text, cwd = read_input()
    if not re.search(r"\bgit\b.*\b(commit|push)\b", text, re.S):
        return
    try:
        violation = violates(text, cwd)
    except ValueError:
        if in_this_project(cwd) and git(cwd, "branch", "--show-current") == PROTECTED:
            block("Blocked: couldn't parse this git command while on `main`. Run it as a simpler command.")
        return
    if violation:
        block(MESSAGE)


if __name__ == "__main__":
    main()
