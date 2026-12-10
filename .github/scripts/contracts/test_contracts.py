"""Jedinični testovi logike reda „Promena kontrakta“. Iz korena repozitorijuma:

    python3 -m unittest discover -s .github/scripts/contracts
"""
import json
import os
import subprocess
import sys
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from contracts import MENTION_MARKER, mention, mentioned_modules, render_row, wants_label  # noqa: E402

COMPOSE = os.path.join(HERE, "..", "pr-checks", "compose_comment.py")
REMOVED = {"status": "ok", "added": 0, "changes": [{
    "kind": "removed", "project": "Maps.Contracts", "type": "Maps.Contracts.IMapsApi",
    "member": "FindPlaceAsync(2)", "before": "Task<PlaceLookup>(double, double)", "after": None,
    "consumers": [{"module": "Games", "team": "games", "members": ["gaga"]}]}]}


def compose(parts):
    """Pokrene compose_comment.py nad datim delovima i vrati (presudu, komentar)."""
    with tempfile.TemporaryDirectory() as tmp:
        os.makedirs(os.path.join(tmp, "parts"))
        for name, data in parts.items():
            json.dump(data, open(os.path.join(tmp, "parts", name), "w", encoding="utf-8"))
        subprocess.run([sys.executable, COMPOSE], cwd=tmp, check=True, capture_output=True)
        return (open(os.path.join(tmp, "verdict.txt")).read(),
                open(os.path.join(tmp, "comment.md"), encoding="utf-8").read())


class RowTests(unittest.TestCase):
    def test_tool_error_says_not_checked_leaves_label_and_does_not_change_verdict(self):
        self.assertIn("nije proveren", render_row({"status": "error"}))
        self.assertIsNone(wants_label({"status": "error"}))
        ok = {"build.json": {"status": "ok"}, "template.json": {"status": "ok"},
              "coverage.json": {"status": "ok", "ratio": None}, "granice.json": {"status": "ok", "row": "✅", "section": []}}
        without, _ = compose(ok)
        with_error, comment = compose({**ok, "contracts.json": {"status": "error"}})
        self.assertEqual(without, with_error)
        self.assertIn("| Promena kontrakta | ⚠️ nije proveren", comment)

    def test_only_additions_and_no_contract_change(self):
        self.assertEqual(render_row({"status": "ok", "added": 2, "changes": []}), "✅ samo dodaci")
        self.assertIsNone(render_row({"status": "none"}))
        self.assertFalse(wants_label({"status": "none"}))
        self.assertTrue(wants_label(REMOVED))


class MentionTests(unittest.TestCase):
    def test_module_already_in_marker_is_not_mentioned_again(self):
        new, body = mention(REMOVED, set())
        self.assertEqual(new, ["Games"])
        self.assertIn("@gaga", body)
        already = mentioned_modules([body])
        self.assertEqual(already, {"Games"})
        self.assertEqual(mention(REMOVED, already), ([], None))
        self.assertIn(MENTION_MARKER, body)

    def test_module_whose_team_has_no_members_is_not_marked_as_mentioned(self):
        lonely = {**REMOVED, "changes": [{**REMOVED["changes"][0],
                  "consumers": [{"module": "Games", "team": "games", "members": []}]}]}
        self.assertEqual(mention(lonely, set()), ([], None))


if __name__ == "__main__":
    unittest.main()
