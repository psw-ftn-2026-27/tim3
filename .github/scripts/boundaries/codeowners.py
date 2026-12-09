"""Generiše .github/CODEOWNERS iz ownership.yml (P1).

Iz korena repozitorijuma:
    python3 .github/scripts/boundaries/codeowners.py           upiše .github/CODEOWNERS
    python3 .github/scripts/boundaries/codeowners.py --check   samo proveri da li se razilaze
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ownership import PLATFORM, load  # noqa: E402

CODEOWNERS = ".github/CODEOWNERS"
COMMAND = "python3 .github/scripts/boundaries/codeowners.py"


def generate(teams):
    def line(pattern, members):
        return " ".join([pattern] + [f"@{m}" for m in members])

    out = ["# GENERISANO iz ownership.yml, ne menjati ručno.",
           f"# Posle izmene ownership.yml pokreni iz korena repozitorijuma: {COMMAND}",
           "# Poslednje pravilo koje odgovara putanji odlučuje, pa platforma (sve ostalo) ide prva.",
           "",
           line("*", teams[PLATFORM]["clanovi"])]
    for name, team in teams.items():
        out.append("")
        out.append(f"# {name}")
        for part in team["delovi"]:
            out.append(line(f"/{part}", team["clanovi"]))
    return "\n".join(out) + "\n"


def differs(teams, current):
    """True kada se postojeći CODEOWNERS (tekst ili None) razlikuje od generisanog."""
    return current != generate(teams)


def main():
    teams = load("ownership.yml")
    if "--check" in sys.argv:
        current = open(CODEOWNERS, encoding="utf-8").read() if os.path.exists(CODEOWNERS) else None
        if differs(teams, current):
            print(f"{CODEOWNERS} se razilazi sa ownership.yml. Pokreni: {COMMAND}")
            sys.exit(1)
        print(f"{CODEOWNERS} odgovara ownership.yml.")
        return
    with open(CODEOWNERS, "w", encoding="utf-8") as f:
        f.write(generate(teams))
    print(f"Upisan {CODEOWNERS}.")


if __name__ == "__main__":
    main()
