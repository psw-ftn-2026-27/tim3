# Ispisuje pokrivenost redova (Coverlet, cobertura) za fajlove Epic isplate.
# Upotreba: python coverage_of.py <coverage.cobertura.xml>
import sys
import xml.etree.ElementTree as ET

FILES = [
    "EpicPayoutCalculation.cs",
    "SubscriptionPayout.cs",
    "SubscriptionSettlementService.cs",
    "ReachedTours.cs",
    "EarningsSummary.cs",
]

lines = {}
for cls in ET.parse(sys.argv[1]).getroot().iter("class"):
    name = cls.get("filename").replace("\\", "/").split("/")[-1]
    if name not in FILES:
        continue
    for line in cls.iter("line"):
        number = int(line.get("number"))
        hit = int(line.get("hits")) > 0
        lines.setdefault(name, {})[number] = lines.get(name, {}).get(number, False) or hit

for name in FILES:
    covered = lines.get(name, {})
    hits = sum(covered.values())
    total = len(covered)
    percent = 100 * hits / total if total else 0
    print(f"| {name} | {hits}/{total} | {percent:.0f}% |")
