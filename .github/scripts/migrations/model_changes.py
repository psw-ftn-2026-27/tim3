"""Model bez migracije: za svaki modul sa bazom proverava da li se model razlikuje od snapshot-a
poslednje migracije (`dotnet ef migrations has-pending-model-changes`).

Isti skript zovu /psw-pre-push i posao build-and-test u ci.yml. Iz korena repozitorijuma:

    python3 .github/scripts/migrations/model_changes.py --all [--no-build] [--configuration Release]
    python3 .github/scripts/migrations/model_changes.py --changed-since <sha>
    python3 .github/scripts/migrations/model_changes.py Exploration Games

--changed-since bira module čiji je model (Domain ili Core, odnosno Persistence) izmenjen od
datog commit-a. Izlazni kod: 0 sve je ✅, 1 neki model je izmenjen bez migracije, 2 nije provereno.
"""
import os
import subprocess
import sys

STARTUP = "backend/Host.Api"
PROTOCOL = "docs/protocols/migracije-lokalni-rad.md"
SETUP = "docs/protocols/podesavanje-radne-stanice.md"
CHANGED = "Changes have been made to the model"

# modul: (projekat sa DbContext-om, DbContext, folderi modela u odnosu na backend/Modules/<modul>/)
MODULES = {
    "Exploration": ("Exploration.Infrastructure", "ExplorationDbContext",
                    ["Exploration.Domain/", "Exploration.Infrastructure/Persistence/"]),
    "Games": ("Games.Infrastructure", "GamesDbContext",
              ["Games.Domain/", "Games.Infrastructure/Persistence/"]),
    "Social": ("Social.Infrastructure", "SocialDbContext",
               ["Social.Domain/", "Social.Infrastructure/Persistence/"]),
    "Payment": ("Payment.Infrastructure", "PaymentDbContext",
                ["Payment.Domain/", "Payment.Infrastructure/Persistence/"]),
    "Identity": ("Identity", "IdentityModuleDbContext",
                 ["Identity/Core/", "Identity/Infrastructure/"]),
    "Maps": ("Maps", "MapsDbContext", ["Maps/Core/", "Maps/Infrastructure/Persistence/"]),
    "Notifications": ("Notifications", "NotificationsDbContext",
                      ["Notifications/Core/", "Notifications/Infrastructure/Persistence/"]),
    "Chats": ("Chats", "ChatsDbContext", ["Chats/Core/", "Chats/Infrastructure/Persistence/"]),
    "Recommendations": ("Recommendations", "RecommendationsDbContext",
                        ["Recommendations/Core/", "Recommendations/Infrastructure/Persistence/"]),
}


def modules_changed(paths):
    """Moduli čiji je model izmenjen, redom iz MODULES."""
    result = []
    for name, (_, _, folders) in MODULES.items():
        prefixes = [f"backend/Modules/{name}/{folder}" for folder in folders]
        if any(p.startswith(prefix) for p in paths for prefix in prefixes):
            result.append(name)
    return result


def check(name, extra):
    project, context, _ = MODULES[name]
    cmd = ["dotnet", "ef", "migrations", "has-pending-model-changes",
           "--project", f"backend/Modules/{name}/{project}", "--startup-project", STARTUP,
           "--context", context] + extra
    p = subprocess.run(cmd, capture_output=True, text=True)
    output = p.stdout + p.stderr
    if p.returncode == 0:
        return "ok", None
    if CHANGED in output:
        return "fail", "model je izmenjen bez migracije"
    lines = [line.strip() for line in output.splitlines() if line.strip()]
    errors = [line for line in lines if "error" in line.lower()]
    return "error", (errors or lines or ["nepoznata greška"])[0][:300]


def main(argv):
    extra, names, i = [], [], 0
    while i < len(argv):
        arg = argv[i]
        if arg == "--all":
            names = list(MODULES)
        elif arg == "--no-build":
            extra.append("--no-build")
        elif arg == "--configuration":
            extra += ["--configuration", argv[i + 1]]
            i += 1
        elif arg == "--changed-since":
            diff = subprocess.run(["git", "diff", "--name-only", "--no-renames", argv[i + 1], "HEAD"],
                                  capture_output=True, text=True, check=True).stdout.split()
            names = modules_changed(diff)
            i += 1
        elif arg in MODULES:
            names.append(arg)
        else:
            print(f"Nepoznat argument ili modul: {arg}. Moduli sa bazom: {', '.join(MODULES)}")
            return 2
        i += 1

    if not names:
        print("⏭ nijedan model nije izmenjen")
        return 0

    if subprocess.run(["dotnet", "ef", "--version"], capture_output=True).returncode != 0:
        print(f"⚠️ nije provereno: `dotnet ef` nije dostupan; pokreni `dotnet tool restore` iz korena "
              f"repozitorijuma (vidi {SETUP})")
        return 2

    in_ci = os.environ.get("GITHUB_ACTIONS") == "true"
    worst = 0
    for name in names:
        status, why = check(name, extra)
        if status == "ok":
            print(f"✅ {name}")
            continue
        mark = "❌" if status == "fail" else "⚠️"
        print(f"{mark} {name}: {why}")
        if in_ci:
            print(f"::error::Modul {name}: {why}. Napravi migraciju po protokolu {PROTOCOL}.")
        worst = max(worst, 1 if status == "fail" else 2)
    return worst


def run(argv):
    """Pad samog skripta (nema `dotnet`, pogrešan SHA) je „nije provereno“ (2), nikad „model
    izmenjen“ (1)."""
    try:
        return main(argv)
    except (OSError, subprocess.CalledProcessError, IndexError) as e:
        print(f"⚠️ nije provereno: {e}")
        return 2


if __name__ == "__main__":
    sys.exit(run(sys.argv[1:]))
