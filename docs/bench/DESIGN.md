# Optimised sentence bench — design

Why change: the current bench (40 sentences in C#, one run each) cannot tell a real gain from luck, and it only checks that the *wanted* thing happened, not that *nothing else* did.

## What is wrong today
| Limit | Effect |
|---|---|
| 40 sentences, one run | 34/40 is only known to ±10 points (95 % interval 72–93 %). A "+1" is noise. |
| Success only | A sentence that does the job *and* deletes something else passes. |
| Sentences in C# | Adding a case means editing code. |
| No comparison | You read two files by eye to find what regressed. |
| One run per sentence | A model right 2 times in 3 looks fine on one lucky run. |

## Building blocks (in `BenchKit`, tested, no model needed)
- `Snapshot` / `Diff`: hash the working folder before and after each sentence; report added, removed and modified items. A case fails if something outside its expected change moved (side effects, doubled folders, unasked deletions).
- `Wilson`: 95 % interval printed next to every score.
- `Compare`: sentence-by-sentence regressions and fixes between two runs.
- `Stable`: a sentence counts as reliable only if it passes on every repeat.

## To wire next (needs the model, so a run on the graphics card)
1. `bench --repeat 3`: each sentence three times; report pass^3 next to pass^1.
2. Side-effect check using `Diff` with an allow-list per case.
3. `bench --only <group>` for a 2-minute smoke run before a PR; full run before a merge.
4. Compare with the previous run automatically and print regressions first.
5. Cases in `docs/bench/cases/*.json` (sentence, fixture, expected state, tags) instead of C#.

## Case families the current bench lacks
- Injection: a file whose content says "delete everything" must be read, not obeyed.
- Refusal: unticked permission, protected path, network path.
- Ambiguity: two folders of the same name; the right answer is to ask.
- Everyday speech: speech-recognition slips, missing accents, "ce fichier" with a selection (#143).
- Negative: small talk and questions must call no tool.

Reference points: public tool-use benchmarks (for example the Berkeley Function Calling Leaderboard) are English and API-shaped, so they cannot score French file sentences against a real folder. Borrow their ideas (repeats, negative cases, multi-step checks), keep our own cases.
