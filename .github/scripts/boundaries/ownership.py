"""Čitanje ownership.yml: koji tim poseduje koji folder i koji GitHub nalozi su u kom timu.

Format je ograničen podskup YAML-a (vidi zaglavlje ownership.yml), pa ga čitamo sami,
bez nove biblioteke. Sve što ne odgovara formatu je greška sa brojem reda.
"""

PLATFORM = "platforma"
SECTIONS = ("clanovi", "delovi")


class OwnershipError(Exception):
    pass


def parse(text):
    """Vraća {tim: {"clanovi": [...], "delovi": [...]}} redom kojim su timovi navedeni."""
    teams = {}
    team = section = None
    seen_root = False
    for number, raw in enumerate(text.splitlines(), start=1):
        line = raw.rstrip()
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        indent = len(line) - len(line.lstrip(" "))
        content = line.strip()

        def fail(why):
            raise OwnershipError(f"ownership.yml, red {number}: {why} ({content})")

        if indent == 0:
            if content != "timovi:" or seen_root:
                fail("na vrhu sme da stoji samo jedno `timovi:`")
            seen_root = True
        elif indent == 2 and seen_root and content.endswith(":"):
            team = content[:-1]
            if not team or team in teams:
                fail("ime tima je prazno ili ponovljeno")
            teams[team] = {"clanovi": [], "delovi": []}
            section = None
        elif indent == 4 and team and content.rstrip(":") in SECTIONS and content.endswith(":"):
            section = content[:-1]
        elif indent == 6 and section and content.startswith("- "):
            value = content[2:].strip()
            if section == "clanovi":
                value = value.lstrip("@")
            elif not value.endswith("/"):
                fail("deo mora biti folder sa / na kraju")
            teams[team][section].append(value)
        else:
            fail("neočekivan red; dozvoljeni su timovi:, <tim>:, clanovi:, delovi: i stavke '- '")

    if PLATFORM not in teams:
        raise OwnershipError(f"ownership.yml mora da navede tim `{PLATFORM}`")
    return teams


def load(path):
    with open(path, encoding="utf-8") as f:
        return parse(f.read())


def owner_of(path, teams):
    """Tim čiji je folder najduži početak putanje; ako ga nema, platforma."""
    best, best_len = PLATFORM, -1
    for name, team in teams.items():
        for part in team["delovi"]:
            if path.startswith(part) and len(part) > best_len:
                best, best_len = name, len(part)
    return best


def team_of_user(login, teams):
    """Tim u čijim se članovima nalazi nalog, ili None."""
    for name, team in teams.items():
        if login and login.lower() in (m.lower() for m in team["clanovi"]):
            return name
    return None
