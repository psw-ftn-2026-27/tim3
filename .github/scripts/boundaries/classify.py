"""Svrstavanje izmenjenih datoteka u tačno jednu kategoriju (P4) i izuzeci koji se označavaju žuto (P6).

Isto svrstavanje koriste posao `granice` u pr-checks.yml, workflow odobrenja kontrakta i /psw-pre-push.
"""
import os
import re

from ownership import PLATFORM, owner_of

CATEGORIES = {
    "own-module": "sopstveni modul",
    "own-contracts": "sopstveni Contracts",
    "foreign-module": "tuđi modul",
    "foreign-contracts": "tuđi Contracts",
    "platform": "platformski fajl",
}

ANALYTICS_EVENTS = "frontend/src/app/shared/analytics/analytics-events.ts"
TEST_REFERENCE = re.compile(r'<ProjectReference\s+Include="([^"]+\.Tests\.csproj)"')
SHARED_TESTS = "Shared.Tests"


def contracts_of(path):
    """Ime Contracts projekta (npr. `Games.Contracts`) kada je datoteka u njegovom folderu, inače None."""
    folders = path.split("/")[:-1]
    for folder in folders:
        if folder.endswith(".Contracts"):
            return folder
    return None


def classify_file(path, author_team, teams):
    owner = owner_of(path, teams)
    contracts = contracts_of(path)
    if contracts:
        category = "own-contracts" if owner == author_team else "foreign-contracts"
    elif owner == author_team:
        category = "own-module"
    elif owner == PLATFORM:
        category = "platform"
    else:
        category = "foreign-module"
    return {"file": path, "category": category, "owner": owner, "contracts": contracts, "note": None}


def _test_references(content):
    names = set()
    for include in TEST_REFERENCE.findall(content or ""):
        name = os.path.splitext(re.split(r"[\\/]", include)[-1])[0]
        if name != SHARED_TESTS:
            names.add(name)
    return names


def exception_note(path, read_head, read_base):
    """Objašnjenje za izuzetak iz P6, ili None. read_* vraćaju sadržaj datoteke ili None."""
    if path == ANALYTICS_EVENTS:
        return ("katalog analitičkih događaja: tim sme da doda svoj događaj, "
                "a platformski tim pregleda ime i parametre")
    if path.endswith(".Tests.csproj"):
        own = os.path.splitext(os.path.basename(path))[0]
        added = _test_references(read_head(path)) - _test_references(read_base(path)) - {own}
        if added:
            names = ", ".join(f"`{n}`" for n in sorted(added))
            return (f"nova referenca na test projekat drugog modula ({names}): dozvoljena radi "
                    f"zajedničkih pomoćnih klasa za testove, ali vezuje testove za tuđi modul")
    return None


def classify(files, author_team, teams, read_head=lambda p: None, read_base=lambda p: None):
    result = []
    for path in files:
        item = classify_file(path, author_team, teams)
        item["note"] = exception_note(path, read_head, read_base)
        result.append(item)
    return result


def is_warning(item):
    """Upozorenje iz P5 ili izuzetak iz P6; tuđi Contracts je blokada, ne upozorenje."""
    return item["note"] is not None or item["category"] in ("foreign-module", "platform")
