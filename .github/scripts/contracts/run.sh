#!/usr/bin/env bash
# Job contracts: poredi javnu površinu *.Contracts na osnovi (HEAD^1 merge ref-a, vrh ciljne
# grane) i na vrhu (sam merge ref), pa upisuje contracts.json. Uvek završava uspešno, jer je
# provera meka (P4); greška ide u contracts.json, pa red piše „nije proveren“.
set -u
HERE="$(cd "$(dirname "$0")" && pwd)"
OUT="${1:-contracts.json}"

error() {
  python3 -c 'import json,sys; json.dump({"status": "error", "error": sys.argv[1]}, open(sys.argv[2], "w"))' "$1" "$OUT"
  echo "Provera kontrakta nije uspela: $1"
  exit 0
}

git rev-parse --verify --quiet HEAD^1 > /dev/null || error "osnova (HEAD^1) nije dostupna"

if ! git diff --name-only HEAD^1 HEAD | grep -q '\.Contracts/'; then
  echo '{"status": "none"}' > "$OUT"
  echo "PR ne menja nijedan *.Contracts."
  exit 0
fi

BASE="$(mktemp -d)"
git archive HEAD^1 backend | tar -x -C "$BASE" || error "osnova ne može da se raspakuje"
git show HEAD^1:ownership.yml > "$BASE/ownership.yml" 2>/dev/null || true

dotnet run --project .github/contracts/ContractSurface -c Release -- "$BASE" . > surface.json \
  || error "alat ContractSurface nije uspeo"
python3 "$HERE/contracts.py" enrich surface.json "$BASE/ownership.yml" "$OUT" \
  || error "rezultat alata ne može da se pročita"
cat "$OUT"
