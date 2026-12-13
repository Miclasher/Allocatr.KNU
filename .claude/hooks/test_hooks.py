"""Run with: python3 -m unittest discover -s .claude/hooks"""
import json
import os
import subprocess
import sys
import tempfile
import unittest

HOOKS = os.path.dirname(os.path.abspath(__file__))
FAKE_TOOL = """#!/bin/sh
echo "$(basename "$0") $*" >> "$TOOL_LOG"
case "$(basename "$0") $*" in "$FAIL_ON"*) echo "boom"; exit 1;; esac
"""


def run_git(directory, *args):
    subprocess.run(["git", "-C", directory, *args], check=True, capture_output=True)


def init_repo(path):
    os.makedirs(path)
    run_git(path, "init", "-b", "main")
    run_git(path, "-c", "user.name=t", "-c", "user.email=t@example.com",
            "-c", "commit.gpgsign=false", "commit", "--allow-empty", "-m", "init")


class HookTestCase(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.temp = os.path.realpath(temp.name)
        self.main = os.path.join(self.temp, "project")
        self.worktree = os.path.join(self.temp, "wt", "feature")
        self.other = os.path.join(self.temp, "other")
        init_repo(self.main)
        init_repo(self.other)
        run_git(self.main, "worktree", "add", "-b", "feature", self.worktree)

    def run_hook(self, script, command, cwd=None, **env):
        return subprocess.run(
            [sys.executable, os.path.join(HOOKS, script)],
            input=json.dumps({"tool_input": {"command": command}, "cwd": cwd or self.main}),
            capture_output=True, text=True,
            env={**os.environ, "CLAUDE_PROJECT_DIR": self.main, **env},
        )


class GuardMainTests(HookTestCase):
    def assert_guard(self, expected, command, cwd=None):
        result = self.run_hook("guard_main.py", command, cwd)
        self.assertEqual(result.returncode, expected, f"{command!r}: {result.stderr}")

    def test_blocks_on_main(self):
        for command in (
            "git commit -m x",
            "git add . && git commit -m x",
            "git add .\ngit commit -m x",
            "git -c user.name=x commit -m x",
            "GIT_EDITOR=true git commit",
            "if true; then git commit -m x; fi",
            "git commit -m \"$(cat <<'EOF'\nDon't break\nEOF\n)\"",
            "git commit -m 'unbalanced",
            "git push",
            "git push origin",
            "git push -u origin HEAD",
            "git checkout missing-file; git commit -m x",
            "git checkout -- feature; git commit -m x",
            "timeout 60 git commit -m x",
            "timeout -k 5 60 git push origin main",
            f"(cd {self.worktree} && git status) && git commit -m x",
            "git commit -m 'a -> b # c' 2>&1 | tail -3",
        ):
            with self.subTest(command):
                self.assert_guard(2, command)

    def test_blocks_reaching_main_from_a_worktree(self):
        for command in (
            f"cd {self.main} && git commit -m x",
            "cd ../../project && git commit -m x",
            f"git -C {self.main} commit -m x",
            "git push origin main",
            "git push origin HEAD:main",
            "git push origin +feature:refs/heads/main",
            "git push origin --delete main",
            "git push --all",
            "git push origin main 2>&1",
            "git checkout -q main && git commit -m x",
            "git checkout main >/dev/null && git merge feature && git push",
        ):
            with self.subTest(command):
                self.assert_guard(2, command, self.worktree)

    def test_allows_work_on_a_branch(self):
        for command in (
            "git commit -m x",
            "git commit -m 'merge main'",
            "git push",
            "git push -u origin feature",
            "git push origin HEAD",
            "git push origin main:feature",
        ):
            with self.subTest(command):
                self.assert_guard(0, command, self.worktree)

    def test_allows_from_main_checkout_when_command_targets_a_branch(self):
        run_git(self.main, "update-ref", "refs/remotes/origin/remote-only", "HEAD")
        for command in (
            f"cd {self.worktree} && git commit -m x",
            f"git -C {self.worktree} commit -m x",
            "git switch -c new && git commit -m x",
            "git checkout -b new && git commit -m x && git push -u origin new",
            f"cd {self.other} && git commit -m x",
            f"pushd {self.worktree} && git commit -m x",
            f"(cd {self.worktree} && git commit -m x)",
            f"cd {self.worktree} && git status # don't worry\ngit commit -m x",
            "git switch -q feature && git commit -m x",
            "git switch feature 2>&1 && git commit -m x",
            "git checkout feature >/dev/null 2>&1 && git commit -m x",
            "git checkout remote-only && git commit -m x",
            "git switch --create=new && git commit -m x",
            "git switch -cnew && git commit -m x",
        ):
            with self.subTest(command):
                self.assert_guard(0, command)

    def test_blocks_after_switching_back_to_main(self):
        self.assert_guard(2, "git switch -c new && git checkout main && git commit -m x")

    def test_ignores_commands_that_only_mention_git(self):
        for command in ("git status", "git log --grep commit", "echo git commit", "echo 'git push'",
                        "cat > notes <<'EOF'\ngit commit -m x\nEOF"):
            with self.subTest(command):
                self.assert_guard(0, command)


class PrGateTests(HookTestCase):
    def setUp(self):
        super().setUp()
        self.log = os.path.join(self.temp, "log")
        self.bin = os.path.join(self.temp, "bin")
        os.makedirs(self.bin)
        for tool in ("dotnet", "npm", "docker"):
            path = os.path.join(self.bin, tool)
            with open(path, "w", encoding="utf-8") as file:
                file.write(FAKE_TOOL)
            os.chmod(path, 0o755)
        for root in (self.main, self.worktree):
            os.makedirs(os.path.join(root, "src", "backend"))
            os.makedirs(os.path.join(root, "src", "frontend", "node_modules"))

    def gate(self, command, cwd=None, fail_on="nothing"):
        return self.run_hook("pr_gate.py", command, cwd, TOOL_LOG=self.log, FAIL_ON=fail_on,
                             PATH=self.bin + os.pathsep + os.environ["PATH"])

    def calls(self):
        if not os.path.exists(self.log):
            return []
        with open(self.log, encoding="utf-8") as file:
            return file.read().splitlines()

    def test_runs_every_suite_then_allows(self):
        result = self.gate("gh pr create --fill", self.worktree)
        self.assertEqual((result.returncode, result.stdout), (0, ""), result.stderr)
        self.assertEqual(self.calls(), [
            "docker info",
            "dotnet build Allocatr.slnx -warnaserror",
            "dotnet test Allocatr.slnx --no-build",
            "npm run build",
            "npm test -- --watch=false",
        ])

    def test_installs_frontend_packages_in_a_fresh_worktree(self):
        os.rmdir(os.path.join(self.worktree, "src", "frontend", "node_modules"))
        self.assertEqual(self.gate("gh pr create", self.worktree).returncode, 0)
        self.assertIn("npm ci", self.calls())

    def test_blocks_when_any_suite_fails(self):
        for command in ("dotnet build", "dotnet test", "npm run build", "npm test"):
            with self.subTest(command):
                result = self.gate("git push && gh pr create --fill", self.worktree, fail_on=command)
                self.assertEqual(result.returncode, 2)
                self.assertIn(command, result.stderr)
                self.assertIn("boom", result.stderr)

    def test_without_docker_skips_integration_tests_and_says_so(self):
        result = self.gate("gh pr create", self.worktree, fail_on="docker info")
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("dotnet test Allocatr.slnx --no-build --filter FullyQualifiedName!~IntegrationTests",
                      self.calls())
        self.assertIn("integration tests were skipped",
                      json.loads(result.stdout)["hookSpecificOutput"]["additionalContext"])

    def test_checks_the_worktree_the_command_moves_to(self):
        os.rmdir(os.path.join(self.worktree, "src", "backend"))
        result = self.gate(f"cd {self.worktree} && gh pr create")
        self.assertEqual(result.returncode, 2)
        self.assertIn(self.worktree, result.stderr)

    def test_checks_the_worktree_of_the_head_branch(self):
        os.rmdir(os.path.join(self.worktree, "src", "backend"))
        for head in ("--head feature", "--head=feature", "-H feature", "-Hfeature", "--head owner:feature"):
            with self.subTest(head):
                result = self.gate(f"gh pr create {head} --fill")
                self.assertEqual(result.returncode, 2)
                self.assertIn(self.worktree, result.stderr)

    def test_blocks_when_the_head_branch_is_not_checked_out(self):
        result = self.gate("gh pr create --head elsewhere --fill")
        self.assertEqual(result.returncode, 2)
        self.assertIn("elsewhere", result.stderr)
        self.assertEqual(self.calls(), [])

    def test_recognises_other_forms_of_the_command(self):
        for command in ("gh pr new", "gh -R o/r pr create", "timeout 900 gh pr create",
                        "gh pr \\\n  create --fill", "url=$(gh pr create --fill)"):
            with self.subTest(command):
                self.assertEqual(self.gate(command, self.worktree, fail_on="dotnet build").returncode, 2)

    def test_blocks_when_the_worktree_is_unknown_or_command_is_unparseable(self):
        for command in ("cd $NOT_SET_ANYWHERE && gh pr create", "gh pr create --title 'oops"):
            with self.subTest(command):
                self.assertEqual(self.gate(command).returncode, 2)
                self.assertEqual(self.calls(), [])

    def test_ignores_other_commands_and_repositories(self):
        for command in ("gh pr view", "gh pr create --help", "echo gh pr create", f"cd {self.other} && gh pr create"):
            with self.subTest(command):
                self.assertEqual(self.gate(command).returncode, 0)
                self.assertEqual(self.calls(), [])


if __name__ == "__main__":
    unittest.main()
