"""Redosled migracija: migracija sa grane ne sme biti generisana bez migracije istog modula koja je
u međuvremenu stigla u ciljnu granu (inače snapshot ne opisuje model i sledeća migracija je pogrešna).

Isti skript zovu /psw-pre-push i posao migrations u ci.yml. Iz korena repozitorijuma:

    python3 .github/scripts/migrations/migration_order.py origin/development

Izlazni kod: 0 u redu ili grana ne dodaje migraciju, 1 pogrešan redosled, 2 osnova nije dostupna.
"""
import os
import re
import subprocess
import sys

PROTOCOL = "docs/protocols/migracije-resavanje-konflikata.md"
MIGRATION = re.compile(r"/[0-9]{14}_[^/]+\.cs$")


def git(*args, check=True):
    p = subprocess.run(["git"] + list(args), capture_output=True, text=True)
    if check and p.returncode != 0:
        raise RuntimeError(p.stderr.strip())
    return p


def migrations(names):
    return [n for n in names if MIGRATION.search(n) and not n.endswith(".Designer.cs")]


def problems(base):
    """Vraća (broj dodatih migracija, [(dodata, postojeća koja joj nedostaje)])."""
    tracked = git("ls-tree", "-r", "--name-only", "HEAD", "backend/Modules").stdout.split()
    folders = sorted({os.path.dirname(n) for n in tracked if "/Migrations/" in n})
    added_count, found = 0, []
    for folder in folders:
        added = migrations(git("diff", "--name-only", "--diff-filter=A", f"{base}...HEAD", "--", folder).stdout.split())
        added_count += len(added)
        existing = migrations(git("ls-tree", "--name-only", base, "--", f"{folder}/").stdout.split())
        for path in added:
            commit = git("log", "--diff-filter=A", "--format=%H", "-1", "HEAD", "--", path).stdout.strip()
            for other in existing:
                if git("cat-file", "-e", f"{commit}:{other}", check=False).returncode != 0:
                    found.append((path, other))
    return added_count, found


def main(argv):
    base = argv[0] if argv else "origin/development"
    if git("rev-parse", "--verify", "--quiet", base, check=False).returncode != 0:
        print(f"⚠️ nije provereno: grana {base} nije dostupna")
        return 2
    added, found = problems(base)
    if not added:
        print("⏭ grana ne dodaje migraciju")
        return 0
    if not found:
        print("✅ migracije su generisane posle svih migracija iz osnove")
        return 0
    in_ci = os.environ.get("GITHUB_ACTIONS") == "true"
    for path, other in found:
        text = (f"Migracija {os.path.basename(path)} je generisana bez migracije {os.path.basename(other)}, "
                f"koja je u međuvremenu stigla u granu {base}. Pratite protokol {PROTOCOL}.")
        print(f"::error file={path}::{text}" if in_ci else f"❌ {path}: {text}")
    return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
