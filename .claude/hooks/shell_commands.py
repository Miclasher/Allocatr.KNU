"""Shared helpers: find the commands a Bash tool call will run, and where."""
import json
import os
import re
import shlex
import subprocess
import sys

HEREDOC = re.compile(r"<<-?[ \t]*(['\"]?)(\w+)\1([^\n]*)\n.*?^[ \t]*\2[ \t]*$", re.S | re.M)
COMMENT_LINE = re.compile(r"^[ \t]*#.*$", re.M)
ASSIGNMENT = re.compile(r"^\w+=")
SEPARATORS = set(";&|()\n")
PREFIXES = {"{", "!", "if", "then", "elif", "else", "do", "while", "until", "time", "command", "env"}


def read_input():
    data = json.load(sys.stdin)
    return data.get("tool_input", {}).get("command", ""), data.get("cwd") or os.getcwd()


def block(message):
    """Exit code 2 denies the tool call and shows stderr to Claude."""
    print(message, file=sys.stderr)
    sys.exit(2)


def git(directory, *args):
    """Output of a git command, or None if it fails or the directory is unknown."""
    if directory is None or not os.path.isdir(directory):
        return None
    result = subprocess.run(["git", "-C", directory, *args], capture_output=True, text=True)
    return result.stdout.strip() if result.returncode == 0 else None


def _repository(directory):
    return git(directory, "rev-parse", "--path-format=absolute", "--git-common-dir")


def in_this_project(directory):
    """True in any worktree of this project, False in unrelated repositories."""
    repository = _repository(directory)
    return repository is not None and repository == _repository(os.environ.get("CLAUDE_PROJECT_DIR"))


def resolve(directory, target):
    """Directory after `cd target`. None if it depends on something we can't evaluate."""
    target = os.path.expanduser(os.path.expandvars(target))
    if "$" in target or "`" in target or target == "-":
        return None
    if os.path.isabs(target):
        return os.path.normpath(target)
    return None if directory is None else os.path.normpath(os.path.join(directory, target))


def commands(text, cwd):
    """Yield (words, directory) per simple command, following `cd`.

    Raises ValueError when the text can't be tokenised (e.g. unbalanced quotes).
    """
    text = HEREDOC.sub(r"\3", text.replace("\\\n", " "))
    lexer = shlex.shlex(COMMENT_LINE.sub("", text), posix=True, punctuation_chars=";&|()\n")
    lexer.whitespace = " \t\r"
    lexer.whitespace_split = True
    lexer.commenters = ""

    segments = [[]]
    for token in lexer:
        if set(token) <= SEPARATORS:
            segments.append([])
        else:
            segments[-1].append(token)

    directory = cwd
    for words in segments:
        while words and (words[0] in PREFIXES or ASSIGNMENT.match(words[0])):
            words = words[1:]
        if not words:
            continue
        if words[0] == "cd":
            directory = resolve(directory, words[1] if len(words) > 1 else "~")
            continue
        yield words, directory
