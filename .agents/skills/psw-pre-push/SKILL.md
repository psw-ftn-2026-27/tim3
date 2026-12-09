---
name: psw-pre-push
description: Proverava studentovu granu pre slanja (čista radna kopija, ime grane, granice modula, build, arhitektura, model bez migracije, a u punom načinu i testovi modula, redosled migracija i klijent), pa za svaku palu proveru prvo pita studenta za uzrok i upućuje na protokol. Pokreće se samo kada student pozove $psw-pre-push.
---

# Provera pre slanja

Input: whatever the student wrote after `$psw-pre-push` in the message that invoked this
skill: `brzi` or `pun`.

The student is about to push their branch and wants to find problems before CI and the
reviewers do. Your job is to run the checks, show the result, and help the student
understand each failure themselves. This skill slows down on purpose: never shorten the
conversation about a failed check to finish sooner.

What you never do here: change a file, commit, push, merge, or run a command that fixes
something (`dotnet ef migrations add`, `npm run lint -- --fix`, `git merge`, `git stash`).
The student fixes the problem; you explain it.

Everything you say is in Serbian (Latin script, ekavian, addressed as "ti"), with code
identifiers, commands and paths in English as they are.

## 1. Mode

The input is `brzi` or `pun`. If it is empty or something else, ask once which mode, in one
short question: `brzi` (čista radna kopija, ime grane, granice modula, build, arhitektura,
model bez migracije) or `pun` (sve iz brzog, plus testovi modula, redosled migracija, lint i
build klijenta). Wait for the answer.

## 2. Run every check of the mode

Run all commands from the repository root unless a step says otherwise. Run every check of
the mode, in the order below, and do not stop at the first failure. Each check ends as ✅,
🟡, ❌ or ⏭ with a reason. Do not ask anything while checks run.

First run `python3 .github/scripts/boundaries/local.py`. It fetches `origin`, and prints
JSON with `branch`, `base` (the merge-base with `origin/development`), `changed` (files
changed since `base`) and `boundaries`. The checks below read from it. "Server change"
means a path in `changed` under `backend/` ending in `.cs`, `.csproj`, `.slnx` or `.props`.
"Client change" means a path in `changed` under `frontend/`.

| # | Provera | Način | Kako |
|---|---|---|---|
| 1 | Čista radna kopija | oba | `git status --porcelain`; any output is ❌ with the listed files. Never skipped. |
| 2 | Ime grane | oba | `branch.status`: `ok` is ✅, `fail` is ❌ with `branch.error`. Never skipped. When ❌, checks 3 and 7 are ⏭ "ime grane nije prošlo". |
| 3 | Granice modula | oba | `boundaries.status`: `ok` ✅; `warn` 🟡 (list each file with its note); `fail` ❌ (list each file with its category `label` and owning team `owner`); `skip` ⏭ with `reason`; `unchecked` ❌ "nije provereno: `origin/development` nije osvežen". |
| 4 | Build rešenja | oba | ⏭ "grana ne menja server" without a server change. Otherwise `dotnet build` in `backend`; ❌ shows the first errors with file and line. When ❌, checks 5, 6 and 7 are ⏭ "build pao". |
| 5 | Arhitektura | oba | ⏭ without a server change. Otherwise `dotnet test Host.Tests --no-build` in `backend`; ❌ names the failed tests. |
| 6 | Model bez migracije | oba | ⏭ "grana ne menja server" without a server change, because nothing was built. Otherwise, on a `platforma/...` branch `python3 .github/scripts/migrations/model_changes.py --all --no-build`, otherwise `... --changed-since <base> --no-build`. Output `⏭ nijedan model nije izmenjen` is ⏭; exit code 0 ✅; 1 ❌ with the modules; 2 ❌ "nije provereno" with the script's message. Without `base` it is ❌ "nije provereno: `origin/development` nije osvežen". |
| 7 | Testovi modula | pun | Module branch: the test project of the branch's module, `dotnet test Modules/<Modul>/<Modul>.Tests --no-build` in `backend` (`exploration` → `Exploration`, and so on); ⏭ when `changed` has no server change under `backend/Modules/<Modul>/`. `platforma/...` branch: every `Modules/*/*.Tests` project and `Shared/Shared.Tests`; ⏭ without a server change. ❌ names the failed tests. |
| 8 | Redosled migracija | pun | `python3 .github/scripts/migrations/migration_order.py origin/development`. Output starting with ⏭ is ⏭; exit code 0 ✅; 1 ❌ with the script's lines; 2 ❌ "nije provereno". |
| 9 | Lint i build klijenta | pun | ⏭ "grana ne menja klijent" without a client change. Otherwise `npm run lint`, then `npm run build`, in `frontend`; ❌ shows the first errors with file and line. |

## 3. Show the result

Print the base first, then one table with every check of the mode, in the order above:

```
Osnova: <prvih 10 znakova base SHA-a> (poslednji zajednički commit grane i origin/development)

| # | Provera | Rezultat | Napomena |
```

`Rezultat` is the mark alone. `Napomena` is the reason for ⏭, the short message for ❌, and
the explanation for 🟡; leave it empty for ✅.

If no check is ❌, say that the branch is ready to push. For each 🟡, add one sentence
saying why it is not a boundary violation and that the reviewer will see it as a warning.
Then stop: the skill is done.

## 4. Talk through each failed check

Take the ❌ checks one at a time, in table order. For each:

1. Show what failed: the file and line when the check gives them, otherwise the check's
   message. Keep it to what the student needs to see.
2. Ask the student what they think the cause is, and stop. Do not suggest a cause, a fix or
   a protocol before they answer, not even as a hint.
3. When they answer, comment on it: say what is right in their reasoning, correct what is
   not, and name the actual cause when they did not find it. Then point to the protocol for
   that check, below, with the section when there is one. Then move to the next ❌.

| Provera | Protokol |
|---|---|
| Čista radna kopija, Build rešenja, Arhitektura, Lint i build klijenta | `docs/protocols/rad-sa-granama.md`, odeljak „Provera pre otvaranja“ |
| Ime grane | `docs/protocols/rad-sa-granama.md`, odeljak „Grana po funkcionalnosti“ (grana se ne preimenuje, pravi se nova) |
| Granice modula | `docs/protocols/zahtevi-platformskom-timu.md` |
| Model bez migracije | `docs/protocols/migracije-lokalni-rad.md`; kada je „nije provereno“ zbog `dotnet ef`, `docs/protocols/podesavanje-radne-stanice.md` |
| Testovi modula | `docs/protocols/testna-baza.md` kada je pad vezan za bazu (konekcija, migracija, seed), inače `docs/protocols/rad-sa-granama.md`, odeljak „Provera pre otvaranja“ |
| Redosled migracija | `docs/protocols/migracije-resavanje-konflikata.md` |

For a failed check with no protocol above, point to
`docs/protocols/zahtevi-platformskom-timu.md`. For Granice modula, do not draft the request
to the platform team; the student writes it.

When you explain a concept, pattern or trade-off that no knowledge-base lesson covers,
start that part on its own line with the exact prefix `Van baze znanja:`.

## 5. Close

After the last failed check, list the protocols you pointed to, one per line, and tell the
student to run `$psw-pre-push` again after fixing. The branch and the code stay exactly as
they were.
