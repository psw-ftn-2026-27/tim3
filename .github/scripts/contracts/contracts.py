"""Promena kontrakta: red u „Stanju PR-a“, labela `menja-kontrakt` i pomen timova čiji moduli
koriste izmenjeni član. Provera je meka (P4): nikad ne ulazi u presudu job-a report.

    python3 contracts.py enrich SURFACE.json OWNERSHIP OUT.json   (job contracts)
    python3 contracts.py notify contracts.json                    (job report; GH_TOKEN, REPO, PR)

contracts.json ima status: none (PR ne menja nijedan *.Contracts), ok ili error.
"""
import json
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "boundaries"))
from ownership import OwnershipError, load  # noqa: E402

LABEL = "menja-kontrakt"
MENTION_MARKER = "psw-pomen-kontrakta"
MARKER = re.compile(r"<!-- " + MENTION_MARKER + r": (\[.*?\]) -->")
KIND = {"removed": "uklonjen", "changed": "promenjen tip"}


# ---------- pravila (bez GitHub-a) ----------

def listed_team(module, teams):
    """Tim koji modul izričito navodi u `delovi`, ili None (bez podrazumevane platforme)."""
    folder = f"backend/Modules/{module}/"
    for name, team in (teams or {}).items():
        if folder in team["delovi"]:
            return name
    return None


def enrich(surface, teams):
    """Dodaje svakom potrošaču tim i članove iz ownership.yml osnove."""
    if surface.get("status") != "ok":
        return surface
    for change in surface["changes"]:
        consumers = []
        for module in change["consumers"]:
            team = listed_team(module, teams)
            members = teams[team]["clanovi"] if team else []
            consumers.append({"module": module, "team": team, "members": members})
        change["consumers"] = consumers
    return surface


def render_row(data):
    """Tekst reda „Promena kontrakta“, ili None kada PR ne menja kontrakt (red se ne prikazuje)."""
    status = data.get("status")
    if status == "none":
        return None
    if status != "ok":
        return "⚠️ nije proveren (greška u alatu), ne blokira"
    count = len(data["changes"])
    if not count:
        return "✅ samo dodaci"
    return f"⚠️ {count} {'izmena kvari' if count == 1 else 'izmene kvare'} postojeći kod, ne blokira"


def _name(change):
    member = f".{change['member']}" if change.get("member") else ""
    return f"`{change['type']}{member}`"


def render_section(data):
    if data.get("status") != "ok" or not data["changes"]:
        return []
    out = ["### ⚠️ Promena kontrakta (savetodavno, ne blokira)", "",
           "| Tip ili član | Izmena | Moduli koji ga koriste |", "|---|---|---|"]
    lonely = set()
    for c in data["changes"]:
        kind = KIND.get(c["kind"], c["kind"])
        if c["kind"] == "changed":
            kind += f": `{c['before']}` → `{c['after']}`"
        users = []
        for u in c["consumers"]:
            users.append(f"{u['module']} (tim `{u['team']}`)" if u["team"] else u["module"])
            if not u["members"]:
                lonely.add(u["module"])
        out.append(f"| {_name(c)} | {kind} | {', '.join(users) or 'nijedan'} |")
    out.append("")
    if lonely:
        out += [f"> Nema koga da se pomene za: {', '.join(sorted(lonely))} (modul nema tim, ili tim "
                f"nema članove u `ownership.yml`).", ""]
    out += ["> Preimenovan član se vidi kao uklonjen stari i dodat nov. Potrošač je modul koji "
            "referencira kontrakt i u svom kodu navodi ime tipa; modul koji tip koristi samo preko "
            "`var` se ne vidi, pa spisak nije konačan. Dogovori izmenu sa timovima sa spiska pre "
            "spajanja; o odobrenju tuđeg kontrakta odlučuje red „Granice modula“.", ""]
    return out


def mentioned_modules(comment_bodies):
    """Moduli iz markera u ranijim komentarima pomena."""
    seen = set()
    for body in comment_bodies:
        for found in MARKER.findall(body or ""):
            seen.update(json.loads(found))
    return seen


def mention(data, already):
    """Novi moduli za pomen i tekst komentara (ili None kada nema novih)."""
    if data.get("status") != "ok":
        return [], None
    # Modul bez članova se ne beleži kao pomenut, da bude pomenut kada tim dobije članove.
    modules = {}
    for c in data["changes"]:
        for u in c["consumers"]:
            if u["members"]:
                modules.setdefault(u["module"], u["members"])
    new = sorted(m for m in modules if m not in already)
    if not new:
        return [], None
    logins = sorted({login for m in new for login in modules[m]})
    marker = json.dumps(sorted(already | set(new)), ensure_ascii=False)
    who = " ".join(f"@{login}" for login in logins)
    body = (f"<!-- {MENTION_MARKER}: {marker} -->\n"
            f"{who}: ovaj PR menja kontrakt koji koristi vaš modul ({', '.join(new)}). "
            f"Spisak izmena je u komentaru „Stanje PR-a“, u odeljku „Promena kontrakta“.")
    return new, body


def wants_label(data):
    """True ili False prema trenutnom stanju, None kada alat nije uspeo (labela se ne dira)."""
    if data.get("status") == "none":
        return False
    if data.get("status") != "ok":
        return None
    return bool(data["changes"])


# ---------- GitHub ----------

def gh(*args, check=True):
    p = subprocess.run(["gh", "api"] + list(args), capture_output=True, text=True)
    if check and p.returncode != 0:
        raise RuntimeError(p.stderr.strip())
    return p.stdout


def notify(data):
    repo, pr = os.environ["REPO"], os.environ["PR"]
    label = wants_label(data)
    if label is True:
        gh("-X", "POST", f"repos/{repo}/issues/{pr}/labels", "-f", f"labels[]={LABEL}")
    elif label is False:
        gh("-X", "DELETE", f"repos/{repo}/issues/{pr}/labels/{LABEL}", check=False)

    bodies = gh("--paginate", f"repos/{repo}/issues/{pr}/comments", "--jq",
                '.[] | select(.user.login == "github-actions[bot]") | .body | @json').splitlines()
    new, body = mention(data, mentioned_modules(json.loads(b) for b in bodies))
    if body:
        gh("-X", "POST", f"repos/{repo}/issues/{pr}/comments", "-f", f"body={body}")
        print("Pomenuti moduli:", ", ".join(new))


def main(argv):
    if argv[0] == "enrich":
        surface = json.load(open(argv[1], encoding="utf-8"))
        try:
            teams = load(argv[2])
        except (OwnershipError, OSError):
            teams = None
        json.dump(enrich(surface, teams), open(argv[3], "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    elif argv[0] == "notify":
        try:
            data = json.load(open(argv[1], encoding="utf-8"))
        except (OSError, ValueError):
            print("Nema rezultata provere kontrakta; labela i pomeni se ne diraju.")
            return
        notify(data)


if __name__ == "__main__":
    main(sys.argv[1:])
