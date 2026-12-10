"""Jedinični testovi skripti za migracije. Iz korena repozitorijuma:

    python3 -m unittest discover -s .github/scripts/migrations
"""
import os
import subprocess
import sys
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from model_changes import modules_changed  # noqa: E402

FOLDER = "backend/Modules/Exploration/Exploration.Infrastructure/Persistence/Migrations"


class MigrationOrderTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.repo = self.tmp.name
        self.git("init", "-q", "-b", "development")
        self.git("config", "user.email", "test@example.com")
        self.git("config", "user.name", "Test")
        self.add("20260101000000_Pocetna.cs", "pocetna")

    def tearDown(self):
        self.tmp.cleanup()

    def git(self, *args):
        return subprocess.run(["git"] + list(args), cwd=self.repo, check=True, capture_output=True, text=True)

    def add(self, name, message):
        os.makedirs(os.path.join(self.repo, FOLDER), exist_ok=True)
        open(os.path.join(self.repo, FOLDER, name), "w").write("// migracija\n")
        self.git("add", ".")
        self.git("commit", "-q", "-m", message)

    def order(self):
        p = subprocess.run([sys.executable, os.path.join(HERE, "migration_order.py"), "development"],
                           cwd=self.repo, capture_output=True, text=True, env={**os.environ, "GITHUB_ACTIONS": ""})
        return p.returncode, p.stdout

    def test_migration_generated_before_the_one_from_development_fails(self):
        self.git("checkout", "-q", "-b", "exploration/x")
        self.git("checkout", "-q", "development")
        self.add("20260201000000_SaDevelopmenta.cs", "stigla u development")
        self.git("checkout", "-q", "exploration/x")
        self.add("20260301000000_SaGrane.cs", "grana")
        code, out = self.order()
        self.assertEqual(code, 1, out)
        self.assertIn("SaDevelopmenta", out)

    def test_migration_generated_after_merging_development_passes(self):
        self.git("checkout", "-q", "-b", "exploration/x")
        self.git("checkout", "-q", "development")
        self.add("20260201000000_SaDevelopmenta.cs", "stigla u development")
        self.git("checkout", "-q", "exploration/x")
        self.git("merge", "-q", "--no-edit", "development")
        self.add("20260301000000_SaGrane.cs", "grana")
        self.assertEqual(self.order()[0], 0)

    def test_branch_without_migration_is_skipped(self):
        self.git("checkout", "-q", "-b", "exploration/x")
        code, out = self.order()
        self.assertEqual(code, 0)
        self.assertIn("⏭", out)


class ModelChangesTests(unittest.TestCase):
    def test_script_failure_is_not_checked_never_model_changed(self):
        from model_changes import run
        self.assertEqual(run(["--changed-since", "nepostojeci-sha"]), 2)


class ModulesChangedTests(unittest.TestCase):
    def test_only_modules_whose_model_changed(self):
        paths = ["backend/Modules/Games/Games.Domain/Quiz.cs",
                 "backend/Modules/Games/Games.Api/QuizController.cs",
                 "backend/Modules/Maps/Maps/Infrastructure/Persistence/MapsDbContext.cs",
                 "backend/Modules/Social/Social.Application/Blogs/BlogService.cs"]
        self.assertEqual(modules_changed(paths), ["Games", "Maps"])


if __name__ == "__main__":
    unittest.main()
