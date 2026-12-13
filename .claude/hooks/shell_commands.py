"""Shared helpers: find the commands a Bash tool call will run, and where."""
import json
import os
import re
import shlex
import subprocess
import sys

HEREDOC = re.compile(r"<<-?[ \t]*(['\"]?)(\w+)\1([^\n]*)\n.*?^[ \t]*\2[ \t]*$", re.S | re.M)
# Quoted strings are matched first so that comments and redirections inside them are kept.
NOISE = re.compile(
    r"""(?P<keep>\\.|"(?:\\.|[^"\\])*"|'[^']*')"""
    r"""|(?:^|(?<=[\s;]))\#[^\n]*"""
    r"""|&?\d*>>?(?:&\d|[ \t]*[^\s;&|()'"]*)""",
    re.S,
)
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


def strip_prefixes(words):
    """Drop keywords, variable assignments and wrappers in front of the real command."""
    while words:
        if words[0] == "timeout":
            words = words[1:]
            while words and words[0].startswith("-"):
                words = words[2:] if words[0] in ("-k", "-s") else words[1:]
            words = words[1:]  # the duration
        elif words[0] in PREFIXES or ASSIGNMENT.match(words[0]):
            words = words[1:]
        else:
            break
    return words


def commands(text, cwd):
    """Yield (words, directory) per simple command, following `cd` and subshells.

    Raises ValueError when the text can't be tokenised (e.g. unbalanced quotes).
    """
    text = HEREDOC.sub(r"\3", text.replace("\\\n", " "))
    text = NOISE.sub(lambda match: match["keep"] or " ", text)
    lexer = shlex.shlex(text, posix=True, punctuation_chars=";&|()\n")
    lexer.whitespace = " \t\r"
    lexer.whitespace_split = True
    lexer.commenters = ""

    directory, outer, words = cwd, [], []
    for token in [*lexer, "\n"]:
        if not set(token) <= SEPARATORS:
            words.append(token)
            continue
        words = strip_prefixes(words)
        if words and words[0] in ("cd", "pushd"):
            directory = resolve(directory, words[1] if len(words) > 1 else "~")
        elif words:
            yield words, directory
        words = []
        for character in token:
            if character == "(":
                outer.append(directory)
            elif character == ")" and outer:
                directory = outer.pop()
