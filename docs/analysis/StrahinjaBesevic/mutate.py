# Rucno mutaciono testiranje isplate Epic pretplate (Payment modul).
# Svaki mutant je jedna mala namerna greska u produkcionom kodu. Skripta je ubaci, pokrene
# Payment.Tests i vrati fajl. Ako testovi padnu, mutant je "ubijen" (testovi bi uhvatili tu
# regresiju); ako prodju, mutant je "preziveo" (regresija bi prosla neprimecena).
#
# Upotreba: python mutate.py <koren-repozitorijuma> [id-mutanta ...]
# Pokretati nad kopijom (git worktree), ne nad radnim direktorijumom u kome se radi.
import pathlib
import subprocess
import sys
import time

PAYMENT = "backend/Modules/Payment/"
CALC = PAYMENT + "Payment.Domain/SubscriptionPayouts/EpicPayoutCalculation.cs"
PAYOUT = PAYMENT + "Payment.Domain/SubscriptionPayouts/SubscriptionPayout.cs"
SERVICE = PAYMENT + "Payment.Application/SubscriptionSettlement/SubscriptionSettlementService.cs"
REACHED = PAYMENT + "Payment.Infrastructure/Exploration/ReachedTours.cs"
SUMMARY = PAYMENT + "Payment.Domain/Earnings/EarningsSummary.cs"
TESTS = PAYMENT + "Payment.Tests/Payment.Tests.csproj"

MUTANTS = [
    ("M01", CALC, "AuthorsSharePercent = 50;", "AuthorsSharePercent = 60;",
     "autori dele 60% umesto 50%"),
    ("M02", CALC, ".Where(product => !ownedTourIds.Contains(product.TourId))", ".Where(product => true)",
     "kupljena tura ipak ucestvuje u podeli"),
    ("M03", CALC, "product.PriceInEc > 0", "product.PriceInEc >= 0",
     "besplatna tura ucestvuje u podeli"),
    ("M04", CALC, "product.AuthorId != subscription.BuyerId && ", "",
     "pretplatnikova sopstvena tura ucestvuje"),
    ("M05", CALC, ".DistinctBy(product => product.TourId)", ".Select(product => product)",
     "tura se ne broji jednom"),
    ("M06", CALC, "authorsPart / tours.Count)", "(int)Math.Ceiling((double)authorsPart / tours.Count))",
     "zaokruzivanje navise umesto nanize"),
    ("M07", CALC, "product.BundleId is null && ", "",
     "proizvod paketa ucestvuje kao tura"),
    ("M08", PAYOUT, "PlatformShareInEc = paidInEc - shares.Sum(share => share.AmountInEc);",
     "PlatformShareInEc = paidInEc;", "platforma zadrzava celu uplatu i pored udela"),
    ("M09", SERVICE, "subscription.BuyerId, period.Term.StartsAt, period.Term.EndsAt);",
     "subscription.BuyerId, period.Term.StartsAt, now);", "setnja posle meseca ulazi u podelu"),
    ("M10", SERVICE, "var ownedTourIds = (await _purchases.GetPurchasedTourIdsAsync(subscription.BuyerId)).ToHashSet();",
     "var ownedTourIds = new HashSet<Guid>();", "servis ne cita kupljene ture"),
    ("M11", SERVICE, "_wallets.Add(wallet);", "",
     "novi novcanik autora se ne cuva"),
    ("M12", SERVICE, "_payouts.Add(_payoutCalculation.PayOut(", "_ = (_payoutCalculation.PayOut(",
     "isplata se ne cuva"),
    ("M13", REACHED, "return _exploration.GetToursWithReachedKeyPointsAsync(buyerId, from, to);",
     "return Task.FromResult(new List<Guid>());", "adapter ka Exploration uvek vraca praznu listu"),
    ("M14", SUMMARY, "periods.Where(period => period.Tier == SubscriptionTier.Rare)", "periods",
     "Epic uplata se racuna platformi i pre isplate"),
]


def run_tests(root):
    started = time.time()
    result = subprocess.run(
        ["dotnet", "test", str(root / TESTS), "--nologo", "-v", "q"],
        capture_output=True, text=True, encoding="utf-8", errors="replace")
    output = result.stdout + result.stderr
    if "error CS" in output:
        outcome = "ne kompajlira se"
    elif result.returncode == 0:
        outcome = "PREZIVEO"
    else:
        outcome = "ubijen"
    failed = [line.strip() for line in output.splitlines() if line.strip().startswith("Failed ")]
    return outcome, failed, time.time() - started


def main():
    root = pathlib.Path(sys.argv[1])
    wanted = set(sys.argv[2:])
    outcome, failed, seconds = run_tests(root)
    print(f"| osnova | - | {outcome} | {seconds:.0f}s | {len(failed)} |", flush=True)
    if outcome != "PREZIVEO":
        print("Testovi ne prolaze bez mutanta, prekidam.")
        print("\n".join(failed))
        return

    for mutant_id, path, old, new, description in MUTANTS:
        if wanted and mutant_id not in wanted:
            continue
        file = root / path
        original = file.read_text(encoding="utf-8")
        if original.count(old) != 1:
            print(f"| {mutant_id} | {description} | tekst nije jedinstven | - | - |", flush=True)
            continue
        file.write_text(original.replace(old, new), encoding="utf-8")
        try:
            outcome, failed, seconds = run_tests(root)
        finally:
            file.write_text(original, encoding="utf-8")
        names = "; ".join(line.removeprefix("Failed ").split(" [")[0].split(".")[-1] for line in failed)
        print(f"| {mutant_id} | {description} | {outcome} | {seconds:.0f}s | {names} |", flush=True)


if __name__ == "__main__":
    main()
