"""Provera granica modula za PR: ime grane, usklađenost CODEOWNERS-a, svrstavanje datoteka i
odobrenje tuđeg Contracts-a. Isti rezultat i isti red „Granice modula“ daju posao `granice`,
job `report` i workflow odobrenja kontrakta, pa ko god piše poslednji piše tačno stanje.

Vlasništvo se čita iz ownership.yml sa osnove PR-a (lokalna putanja), nikad iz samog PR-a,
da autor ne može u istom PR-u da se upiše u tuđi tim.

    python3 check.py OWNERSHIP OUT.json [--update-comment] [--status]

Okruženje: GH_TOKEN, REPO, PR.
"""
import json
import os
import re
import subprocess
import sys
from urllib.parse import quote

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from approval import contract_approvals, waiting  # noqa: E402
from branch_name import PATTERN, check as check_branch  # noqa: E402
from classify import CATEGORIES, classify, is_warning  # noqa: E402
from codeowners import COMMAND, differs  # noqa: E402
from ownership import PLATFORM, OwnershipError, load, parse, team_of_user  # noqa: E402

ROW_START, ROW_END = "<!--granice-->", "<!--/granice-->"
COMMENT_MARKER = "<!-- teamtracker-pr-checks -->"
STATUS_CONTEXT = "odobrenje-kontrakta"
PROTOCOL = "docs/protocols/rad-sa-granama.md"
MAX_LISTED = 30


# ---------- pravila (bez GitHub-a) ----------

def evaluate(branch, author, files, reviews, teams, head_ownership, head_codeowners,
             read_head=lambda p: None, read_base=lambda p: None):
    branch_team, branch_error = check_branch(branch, teams)

    codeowners_error = None
    try:
        if head_ownership is None:
            codeowners_error = ("grana još nema `ownership.yml`; spoji `development` u granu "
                                "(vidi „Dnevna higijena“ u rad-sa-granama.md)")
        elif differs(parse(head_ownership), head_codeowners):
            codeowners_error = "`.github/CODEOWNERS` se razilazi sa `ownership.yml`"
    except OwnershipError as e:
        codeowners_error = str(e)

    author_team = team_of_user(author, teams)
    classified = classify(files, author_team, teams, read_head, read_base)
    approvals = contract_approvals(classified, reviews, teams)
    platform_branch = branch_team == PLATFORM

    return {
        "status": "fail" if (branch_error or codeowners_error) else "ok",
        "error": None,
        "branch": branch,
        "branchError": branch_error,
        "codeownersError": codeowners_error,
        "ownershipMissing": head_ownership is None,
        "author": author,
        "authorTeam": author_team,
        "platformBranch": platform_branch,
        # P3 i P10: svrstavanje se ne prikazuje van obrasca ni na platformskoj grani
        "showFiles": branch_error is None and not platform_branch,
        "files": classified,
        "approvals": approvals,
        "approval": "fail" if waiting(approvals) else "ok",
    }


def render_row(r):
    if r.get("error"):
        return f"⚠️ **nije provereno**: {r['error']}"
    parts = []
    if r["codeownersError"]:
        parts.append("❌ **CODEOWNERS se razilazi sa `ownership.yml`**")
    if r["branchError"]:
        parts.append(f"❌ **ime grane ne prati obrazac `{PATTERN}`**")
    for a in waiting(r["approvals"]):
        parts.append(f"❌ **čeka odobrenje tima `{a['team']}` ({a['contracts']})**")
    if r["platformBranch"]:
        parts.append("⏭ grana `platforma/...`: granice modula se ne proveravaju")
    elif r["showFiles"]:
        warnings = sum(1 for f in r["files"] if is_warning(f))
        if warnings:
            parts.append(f"🟡 {warnings} {'upozorenje' if warnings == 1 else 'upozorenja'}")
    approved = [a for a in r["approvals"] if a["approvedBy"]]
    if approved:
        parts.append("✅ odobrio " + ", ".join(f"`{a['team']}` ({a['contracts']})" for a in approved))
    if not parts:
        parts.append("✅ samo sopstveni modul")
    return " · ".join(parts)


def render_section(r):
    if r.get("error"):
        return []
    out = []
    if r["branchError"]:
        out += [f"- ❌ **Ime grane**: {r['branchError']}. Grana se ne preimenuje: napravi novu granu "
                f"po obrascu od svežeg `development`-a, prenesi izmene i otvori nov PR "
                f"(vidi `{PROTOCOL}`)."]
    if r["ownershipMissing"]:
        out += [f"- ❌ **CODEOWNERS**: {r['codeownersError']}."]
    elif r["codeownersError"]:
        out += [f"- ❌ **CODEOWNERS**: {r['codeownersError']}. Iz korena repozitorijuma pokreni "
                f"`{COMMAND}` i commit-uj `.github/CODEOWNERS`."]
    for a in waiting(r["approvals"]):
        if a["members"] == 0:
            out += [f"- ❌ Tim `{a['team']}` nema članove u `ownership.yml`, pa niko ne može da odobri "
                    f"{a['contracts']}. Javi se platformskom timu."]
    if r["platformBranch"]:
        out += ["- ⏭ Na grani `platforma/...` granice modula se ne proveravaju; odobrenje vlasnika "
                "tuđeg Contracts-a i dalje važi."]
    if r["showFiles"]:
        if r["authorTeam"] is None:
            out += [f"- Autor `{r['author']}` nije ni u jednom timu u `ownership.yml`, pa se nijedan "
                    f"modul ne računa kao sopstveni."]
        out += _files_by_category(r)
    if not out:
        return []
    return ["### Granice modula", ""] + out + [""]


def _files_by_category(r):
    out = []
    for key in ("foreign-contracts", "foreign-module", "platform", "own-contracts", "own-module"):
        items = [f for f in r["files"] if f["category"] == key]
        if not items:
            continue
        name = CATEGORIES[key]
        if key.startswith("own") and not any(f["note"] for f in items):
            out.append(f"- ✅ **{name}**: {len(items)}")
            continue
        mark = "❌" if key == "foreign-contracts" else ("🟡" if key in ("foreign-module", "platform") else "✅")
        out.append(f"- {mark} **{name}**: {len(items)}")
        for f in items[:MAX_LISTED]:
            line = f"  - `{f['file']}`"
            if key != "platform" and not key.startswith("own"):
                line += f" (tim `{f['owner']}`)"
            if f["note"]:
                line += f" · 🟡 {f['note']}"
            out.append(line)
        if len(items) > MAX_LISTED:
            out.append(f"  - … i još {len(items) - MAX_LISTED}")
    if any(f["category"] == "foreign-contracts" for f in r["files"]):
        out.append("")
        out.append("> Tuđi Contracts je javna površina drugog modula: PR se spaja tek kada ga odobri "
                   "član tima vlasnika, a provera se sama ponovo izvrši posle odobrenja.")
    elif any(is_warning(f) for f in r["files"]):
        out.append("")
        out.append("> 🟡 je upozorenje i ne blokira spajanje. Recenzent: proveri da li je izmena van "
                   "sopstvenog modula dogovorena sa timom vlasnikom.")
    return out


def status_description(r):
    if r.get("error"):
        return "error", "nije provereno: greška u alatu"
    pending = waiting(r["approvals"])
    if pending:
        text = "; ".join(f"čeka odobrenje tima {a['team']} ({a['contracts']})" for a in pending)
        return "failure", text[:140]
    if r["approvals"]:
        return "success", "tuđi Contracts je odobren"
    return "success", "PR ne menja tuđi Contracts"


def replace_row(body, row):
    pattern = re.compile(re.escape(ROW_START) + ".*?" + re.escape(ROW_END), re.S)
    return pattern.sub(lambda _: ROW_START + row + ROW_END, body, count=1)


# ---------- GitHub ----------

def gh(*args, raw=False, allow_missing=False):
    cmd = ["gh", "api"] + (["-H", "Accept: application/vnd.github.raw+json"] if raw else []) + list(args)
    p = subprocess.run(cmd, capture_output=True, text=True)
    if p.returncode != 0:
        if allow_missing and "404" in (p.stderr + p.stdout):
            return None
        raise RuntimeError(f"gh api {' '.join(args)}: {p.stderr.strip()}")
    return p.stdout


def gh_list(path):
    text = gh("--paginate", path, "--jq", ".[]")
    return [json.loads(line) for line in text.splitlines() if line.strip()]


def content(repo, path, sha):
    return gh(f"repos/{repo}/contents/{quote(path)}?ref={sha}", raw=True, allow_missing=True)


def run(ownership_path):
    repo, pr = os.environ["REPO"], os.environ["PR"]
    teams = load(ownership_path)
    info = json.loads(gh(f"repos/{repo}/pulls/{pr}"))
    head, base = info["head"]["sha"], info["base"]["sha"]
    # CODEOWNERS se poredi na spoju grane sa osnovom, da PR otvoren pre uvođenja ownership.yml
    # ne padne samo zato što ga njegova grana još nema.
    merged = info.get("merge_commit_sha") or head
    files = []
    for f in gh_list(f"repos/{repo}/pulls/{pr}/files"):
        files.append(f["filename"])
        if f.get("previous_filename"):
            files.append(f["previous_filename"])
    reviews = gh_list(f"repos/{repo}/pulls/{pr}/reviews")
    result = evaluate(
        branch=info["head"]["ref"], author=info["user"]["login"], files=sorted(set(files)),
        reviews=reviews, teams=teams,
        head_ownership=content(repo, "ownership.yml", merged),
        head_codeowners=content(repo, ".github/CODEOWNERS", merged),
        read_head=lambda p: content(repo, p, head),
        read_base=lambda p: content(repo, p, base))
    result["headSha"] = head
    return result


def update_comment(row):
    repo, pr = os.environ["REPO"], os.environ["PR"]
    for c in gh_list(f"repos/{repo}/issues/{pr}/comments"):
        body = c.get("body") or ""
        if c["user"]["login"] == "github-actions[bot]" and COMMENT_MARKER in body and ROW_START in body:
            new = replace_row(body, row)
            if new != body:
                gh("-X", "PATCH", f"repos/{repo}/issues/comments/{c['id']}", "-f", f"body={new}")
            return
    print("Komentar „Stanje PR-a“ još ne postoji; red će upisati job report.")


def set_status(sha, state, description):
    repo = os.environ["REPO"]
    url = f"{os.environ.get('GITHUB_SERVER_URL', 'https://github.com')}/{repo}/actions/runs/{os.environ.get('GITHUB_RUN_ID', '')}"
    gh("-X", "POST", f"repos/{repo}/statuses/{sha}", "-f", f"state={state}",
       "-f", f"context={STATUS_CONTEXT}", "-f", f"description={description}", "-f", f"target_url={url}")


def main():
    ownership_path, out = sys.argv[1], sys.argv[2]
    try:
        result = run(ownership_path)
    except (OwnershipError, RuntimeError, KeyError, OSError) as e:
        result = {"status": "error", "error": str(e), "approval": "error"}
    result["row"] = ROW_START + render_row(result) + ROW_END
    result["section"] = render_section(result)
    with open(out, "w", encoding="utf-8") as f:
        json.dump(result, f, ensure_ascii=False, indent=2)
    print(render_row(result))

    if "--update-comment" in sys.argv and not result.get("error"):
        update_comment(render_row(result))
    if "--status" in sys.argv:
        state, description = status_description(result)
        sha = result.get("headSha") or os.environ.get("HEAD_SHA")
        if sha:
            set_status(sha, state, description)
        print(f"Status {STATUS_CONTEXT}: {state} ({description})")
        if result.get("error"):
            sys.exit(1)


if __name__ == "__main__":
    main()
