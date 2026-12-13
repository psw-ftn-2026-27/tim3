"""Odobrenje tuđeg Contracts-a (P7–P9): član tima vlasnika mora da odobri PR.

Zavisi samo od izmenjenih datoteka, autora i trenutnih recenzija, a ne od imena grane (P9).
"""


def latest_states(reviews):
    """Poslednje stanje recenzije po nalogu. Komentar bez odluke ne poništava ranije odobrenje."""
    states = {}
    for review in reviews:
        login = (review.get("user") or {}).get("login")
        state = review.get("state")
        if login and state in ("APPROVED", "CHANGES_REQUESTED", "DISMISSED"):
            states[login.lower()] = state
    return states


def contract_approvals(classified, reviews, teams):
    """Za svaki tuđi Contracts: tim vlasnik, ko je odobrio (ili None) i broj članova tima."""
    approved = {login for login, state in latest_states(reviews).items() if state == "APPROVED"}
    seen, result = set(), []
    for item in classified:
        if item["category"] != "foreign-contracts":
            continue
        key = (item["owner"], item["contracts"])
        if key in seen:
            continue
        seen.add(key)
        members = teams[item["owner"]]["clanovi"]
        by = next((m for m in members if m.lower() in approved), None)
        result.append({"team": item["owner"], "contracts": item["contracts"],
                       "approvedBy": by, "members": len(members)})
    return result


def waiting(approvals):
    return [a for a in approvals if a["approvedBy"] is None]
