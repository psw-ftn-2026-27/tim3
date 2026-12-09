"""Provera imena grane (P2): <modul>/<kratak-opis>, gde je modul jedan od timova iz ownership.yml."""
import re

PATTERN = "<modul>/<kratak-opis>"
DESCRIPTION = re.compile(r"^[a-z0-9]+(-[a-z0-9]+)*$")


def check(branch, teams):
    """Vraća (tim, None) kada ime prati obrazac, a (None, razlog) kada ne prati."""
    modules = ", ".join(f"`{name}`" for name in teams)
    prefix, slash, description = branch.partition("/")
    if not slash or prefix not in teams:
        return None, (f"ime grane `{branch}` ne prati obrazac `{PATTERN}`, "
                      f"gde je modul jedan od: {modules}")
    if not DESCRIPTION.match(description):
        return None, (f"kratak opis u imenu grane `{branch}` sme da ima samo mala slova "
                      f"bez dijakritika, cifre i crtice između reči (npr. `{prefix}/ocena-ture`)")
    return prefix, None
