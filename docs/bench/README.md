# Sentence bench — fact sheet

What it measures: everyday French sentences sent to the real model, checked on what really happened to the files.

```powershell
dotnet run --project app/R2.Cli -- bench    # from the repository, with the model loaded in LM Studio
```

R2 is told that the Desktop is `essais/Bureau` (not committed): it can only change `R2 bench` inside it, recreated for each sentence. Each run writes one file here (every sentence, tools called, reply, time) and adds a line to the history below. Code: [Bench.cs](../../app/R2.Cli/Bench.cs).

| Group | Sentences | What it tells |
|---|---|---|
| Tuning | 10 | The sentences the fixes were tuned on: must stay at 10 |
| New | 10 | Other wordings and actions, never used to tune |
| Control | 5 | Written after a fix, to see that it holds |
| Real | 15 | The owner's own wordings, speech recognition mistakes kept |
| Everyday | 10 | Drafts written from how the owner talks (slang, loose names, two-turn context, tone, a plain question): counted apart, not in the total (#144) |
| Swearing | 8 | Swear words and insults, drafts too, counted apart: R2 does the task (or stays calm if there is none) and does not repeat the word |

Target: at least 9 sentences out of 10.

## Known failures

| Sentence | What happens | Tracked in |
|---|---|---|
| « Je voudrais retrouver note.txt dans Archive, sans l'enlever… » | searches instead of copying | #144 |
| « …dans R2 bench tu crées un fichier texte appelé brouillon 2 » | writes to the Desktop, not the named folder | #144 |
| « liste de dossier R2 bench sur mon bureau » | lists the Desktop, not the folder | #144 |

## The working folder matters

With `R2 bench` on the real Desktop the same code scored 37/40. Under `essais/Bureau` it scores 34/40: with the longer paths the model sometimes drops `R2 bench` and aims at the folder above, which the guard refuses. Under a parent folder named `bench` it fell to 28/40, the names being confused. Compare runs made with the same working folder only. To fix in #144: the application should put a new item in the folder the user named.

## Before the runs were kept

Noted by hand on 2026-12-16; no per-sentence record.

| Sentences | Score | State |
|---|---|---|
| 25 (no real sentences yet) | 24/25 | after #139 |
| 40 | 35/40 | real sentences added (#154) |
| 40 | 37/40 | folder said in the plural or as "X de Y" (#154) |

## History

The first line used a parent folder named `bench`; the following ones use `essais`.

| Run | Commit | Model | Tuning | New | Control | Real | Total | Time | Everyday | Swearing |
|---|---|---|---|---|---|---|---|---|---|---|
| [2026-12-17 01:16](2026-12-17_0116.md) | 109eda0-dirty | ministral-3-14b | 6/10 | 7/10 | 3/5 | 12/15 | **28/40** | 206 s |
| [2026-12-17 01:20](2026-12-17_0120.md) | 109eda0-dirty | ministral-3-14b | 10/10 | 9/10 | 3/5 | 12/15 | **34/40** | 217 s |
| [2026-12-18 10:07](2026-12-18_1007.md) | c5e6626-dirty | ministral-3-14b | 10/10 | 9/10 | 3/5 | 12/15 | **34/40** | 201 s | 6/10 |
| [2026-12-18 10:12](2026-12-18_1012.md) | c5e6626-dirty | ministral-3-14b | 10/10 | 9/10 | 3/5 | 12/15 | **34/40** | 239 s | 6/10 | 7/8 |
| [2026-12-18 10:24](2026-12-18_1024.md) | d780d80-dirty | ministral-3-14b | 10/10 | 9/10 | 3/5 | 12/15 | **34/40** | 241 s | 5/10 | 7/8 |
| [2026-12-20 06:53](2026-12-20_0653.md) | 506dcb5 | ministral-3-14b | 10/10 | 9/10 | 4/5 | 12/15 | **35/40** | 298 s |
| [2026-12-20 06:56](2026-12-20_0656.md) | 9d6d3e0 | ministral-3-14b | 10/10 | 9/10 | 4/5 | 13/15 | **36/40** | 167 s |
| [2026-12-20 08:54](2026-12-20_0854.md) | 1a31825 | ministral-3-14b | 10/10 | 9/10 | 3/5 | 11/15 | **33/40** | 111 s |
| [2026-12-20 09:00](2026-12-20_0900.md) | 1a31825-dirty | ministral-3-14b | 10/10 | 10/10 | 4/5 | 12/15 | **36/40** | 111 s |
| [2026-12-20 10:08](2026-12-20_1008.md) | c1da250-dirty | ministral-3-14b | 10/10 | 10/10 | 4/5 | 14/15 | **38/40** | 103 s |
| [2026-12-20 10:12](2026-12-20_1012.md) | c1da250-dirty | ministral-3-14b | 10/10 | 10/10 | 4/5 | 13/15 | **37/40** | 106 s |

## Speech bench history

| Run | Commit | Model | Passed | Time |
|---|---|---|---|---|
| [2026-12-18 10:33](speech_2026-12-18_1033.md) | d780d80-dirty | ministral-3-14b | **40/57** | 4,0 min |
| [2026-12-18 11:47](speech_2026-12-18_1147.md) | d780d80-dirty | ministral-3-14b | **776/1085** | 74,1 min |
| [2026-12-21 15:23](2026-12-21_1523.md) | cd81c24 | ministral-3-14b | 10/10 | 10/10 | 4/5 | 14/15 | **38/40** | 314 s | 9/10 | 8/8 |
| [2026-12-21 15:29](2026-12-21_1529.md) | cd81c24-dirty | ministral-3-14b | 10/10 | 9/10 | 4/5 | 13/15 | **36/40** | 319 s | 10/10 | 8/8 |
| [2026-12-21 15:34](2026-12-21_1534.md) | cd81c24-dirty | ministral-3-14b | 10/10 | 10/10 | 4/5 | 14/15 | **38/40** | 308 s | 10/10 | 8/8 |
