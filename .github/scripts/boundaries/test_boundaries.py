"""Jedinični testovi pravila granica modula. Iz korena repozitorijuma:

    python3 -m unittest discover -s .github/scripts/boundaries
"""
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from approval import contract_approvals, waiting  # noqa: E402
from branch_name import check as check_branch  # noqa: E402
from check import evaluate, render_row, replace_row, ROW_START, ROW_END  # noqa: E402
from classify import classify, classify_file  # noqa: E402
from codeowners import differs, generate  # noqa: E402
from ownership import OwnershipError, owner_of, parse  # noqa: E402

OWNERSHIP = """
timovi:
  exploration:
    clanovi:
      - ana
    delovi:
      - backend/Modules/Exploration/
      - frontend/src/app/modules/exploration/
  games:
    clanovi:
      - gaga
    delovi:
      - backend/Modules/Games/
  platforma:
    clanovi:
      - pera
    delovi:
      - backend/Modules/Identity/
"""
TEAMS = parse(OWNERSHIP)


class OwnershipTests(unittest.TestCase):
    def test_file_nobody_lists_belongs_to_platform(self):
        self.assertEqual(owner_of("backend/Shared/Shared.Domain/Entity.cs", TEAMS), "platforma")

    def test_bad_indentation_is_an_error(self):
        with self.assertRaises(OwnershipError):
            parse("timovi:\n  games:\n     clanovi:\n")


class ClassifyTests(unittest.TestCase):
    def test_other_teams_contracts_is_foreign_contracts(self):
        item = classify_file("backend/Modules/Games/Games.Contracts/IGamesApi.cs", "exploration", TEAMS)
        self.assertEqual(item["category"], "foreign-contracts")
        self.assertEqual(item["owner"], "games")

    def test_own_contracts_needs_no_approval(self):
        files = ["backend/Modules/Exploration/Exploration.Contracts/IExplorationApi.cs"]
        classified = classify(files, "exploration", TEAMS)
        self.assertEqual(classified[0]["category"], "own-contracts")
        self.assertEqual(contract_approvals(classified, [], TEAMS), [])

    def test_identity_contracts_is_foreign_contracts_owned_by_platform(self):
        item = classify_file("backend/Modules/Identity/Identity.Contracts/IIdentityApi.cs", "exploration", TEAMS)
        self.assertEqual((item["category"], item["owner"]), ("foreign-contracts", "platforma"))

    def test_other_categories(self):
        def category(path):
            return classify_file(path, "exploration", TEAMS)["category"]
        self.assertEqual(category("backend/Modules/Exploration/Exploration.Domain/Tour.cs"), "own-module")
        self.assertEqual(category("backend/Modules/Games/Games.Domain/Quiz.cs"), "foreign-module")
        self.assertEqual(category("backend/Host.Api/Program.cs"), "platform")

    def test_new_reference_to_other_modules_test_project_gets_a_note(self):
        path = "backend/Modules/Exploration/Exploration.Tests/Exploration.Tests.csproj"
        before = '<ProjectReference Include="..\\..\\..\\Shared\\Shared.Tests\\Shared.Tests.csproj" />'
        after = before + '<ProjectReference Include="..\\..\\Games\\Games.Tests\\Games.Tests.csproj" />'
        item = classify([path], "exploration", TEAMS, lambda p: after, lambda p: before)[0]
        self.assertIn("Games.Tests", item["note"])
        unchanged = classify([path], "exploration", TEAMS, lambda p: after, lambda p: after)[0]
        self.assertIsNone(unchanged["note"])


class BranchTests(unittest.TestCase):
    def test_module_and_platform_branches_pass(self):
        self.assertEqual(check_branch("exploration/ocena-ture", TEAMS), ("exploration", None))
        self.assertEqual(check_branch("platforma/x", TEAMS), ("platforma", None))

    def test_unknown_prefix_or_module_fails(self):
        self.assertIsNotNone(check_branch("feature/x", TEAMS)[1])
        self.assertIsNotNone(check_branch("payment/x", TEAMS)[1])
        self.assertIsNotNone(check_branch("exploration", TEAMS)[1])


class CodeownersTests(unittest.TestCase):
    def test_generated_file_matches(self):
        self.assertFalse(differs(TEAMS, generate(TEAMS)))

    def test_changed_or_missing_file_differs(self):
        self.assertTrue(differs(TEAMS, generate(TEAMS).replace("@gaga", "@neko")))
        self.assertTrue(differs(TEAMS, None))


class ApprovalTests(unittest.TestCase):
    FILES = ["backend/Modules/Games/Games.Contracts/IGamesApi.cs"]

    def evaluate(self, reviews, branch="exploration/x"):
        return evaluate(branch, "ana", self.FILES, reviews, TEAMS, OWNERSHIP, generate(TEAMS))

    def test_waits_until_a_member_of_the_owner_team_approves(self):
        other = [{"user": {"login": "pera"}, "state": "APPROVED"}]
        self.assertEqual(self.evaluate(other)["approval"], "fail")
        owner = other + [{"user": {"login": "Gaga"}, "state": "APPROVED"}]
        self.assertEqual(self.evaluate(owner)["approval"], "ok")

    def test_later_change_request_cancels_approval(self):
        reviews = [{"user": {"login": "gaga"}, "state": "APPROVED"},
                   {"user": {"login": "gaga"}, "state": "COMMENTED"},
                   {"user": {"login": "gaga"}, "state": "CHANGES_REQUESTED"}]
        self.assertEqual(waiting(contract_approvals(classify(self.FILES, "exploration", TEAMS), reviews, TEAMS))[0]["team"], "games")

    def test_platform_branch_still_waits_but_does_not_show_files(self):
        r = self.evaluate([], branch="platforma/x")
        self.assertEqual(r["approval"], "fail")
        self.assertFalse(r["showFiles"])
        self.assertIn("čeka odobrenje tima `games`", render_row(r))

    def test_row_is_replaced_between_markers(self):
        body = f"| Granice modula | {ROW_START}❌ staro{ROW_END} |"
        self.assertEqual(replace_row(body, "✅ novo"), f"| Granice modula | {ROW_START}✅ novo{ROW_END} |")


class LocalTests(unittest.TestCase):
    def test_failed_fetch_is_unchecked_never_ok(self):
        from local import boundaries
        r = boundaries("exploration", ["backend/Modules/Exploration/Exploration.Domain/Tour.cs"], False, TEAMS)
        self.assertEqual(r["status"], "unchecked")

    def test_analytics_events_is_a_warning_and_foreign_module_fails(self):
        from local import boundaries
        r = boundaries("exploration", ["frontend/src/app/shared/analytics/analytics-events.ts"], True, TEAMS)
        self.assertEqual(r["status"], "warn")
        r = boundaries("exploration", ["backend/Modules/Games/Games.Domain/Quiz.cs"], True, TEAMS)
        self.assertEqual(r["status"], "fail")


if __name__ == "__main__":
    unittest.main()
