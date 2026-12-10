"""Ime grane i granice modula za /psw-pre-push, istim pravilima kao posao `granice` u pr-checks.yml.

Iz korena repozitorijuma, na studentovoj grani:

    python3 .github/scripts/boundaries/local.py

Prvo osveži origin (git fetch origin), pa poredi granu sa poslednjim zajedničkim commit-om grane
i origin/development (merge-base), da tuđi rad koji je u međuvremenu stigao u development ne
izgleda kao studentova izmena. Ispisuje JSON:

    branch      {status: ok|fail, name, team, error}
    base        SHA osnove ili null
    changed     izmenjene datoteke prema osnovi
    boundaries  {status: ok|warn|fail|skip|unchecked, reason, files}

Za razliku od CI-ja, ovde je modul autora modul iz imena grane, a svaka izmena van sopstvenog
modula i sopstvenog Contracts-a je ❌, jer se pre slanja razgovara o njoj. Izuzeci iz P6 su 🟡.
"""
import json
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from branch_name import check as check_branch  # noqa: E402
from classify import CATEGORIES, classify  # noqa: E402
from ownership import PLATFORM, OwnershipError, load  # noqa: E402

BASE_BRANCH = "origin/development"


def git(*args):
    p = subprocess.run(["git"] + list(args), capture_output=True, text=True)
    return p.stdout if p.returncode == 0 else None


def boundaries(team, files, fetched, teams, read_head=lambda p: None, read_base=lambda p: None):
    if team is None:
        return {"status": "skip", "reason": "nema modula autora (ime grane nije prošlo)", "files": []}
    if not fetched:
        return {"status": "unchecked", "reason": f"nije provereno: `{BASE_BRANCH}` nije osvežen", "files": []}
    if team == PLATFORM:
        return {"status": "skip", "reason": "grana `platforma/...`: granice modula se ne proveravaju", "files": []}
    classified = classify(files, team, teams, read_head, read_base)
    outside = [f for f in classified if not f["category"].startswith("own") and not f["note"]]
    noted = [f for f in classified if f["note"]]
    for f in classified:
        f["label"] = CATEGORIES[f["category"]]
    if outside:
        return {"status": "fail", "reason": f"{len(outside)} datoteka van sopstvenog modula",
                "files": outside + noted}
    if noted:
        return {"status": "warn", "reason": "izuzeci koji nisu kršenje granice", "files": noted}
    return {"status": "ok", "reason": None, "files": []}


def main():
    result = {"branch": {}, "base": None, "changed": [], "boundaries": {}}
    name = (git("rev-parse", "--abbrev-ref", "HEAD") or "").strip()
    try:
        teams = load("ownership.yml")
        team, error = check_branch(name, teams)
    except (OwnershipError, OSError) as e:
        teams, team, error = None, None, f"`ownership.yml` ne može da se pročita: {e}"
    result["branch"] = {"status": "fail" if error else "ok", "name": name, "team": team, "error": error}

    fetched = git("fetch", "origin") is not None
    base = (git("merge-base", "HEAD", BASE_BRANCH) or "").strip() or None
    result["base"] = base
    if base:
        result["changed"] = (git("diff", "--name-only", "--no-renames", base, "HEAD") or "").split()

    result["boundaries"] = boundaries(
        team, result["changed"], fetched and base is not None, teams,
        read_head=lambda p: git("show", f"HEAD:{p}"),
        read_base=lambda p: git("show", f"{base}:{p}"))
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
