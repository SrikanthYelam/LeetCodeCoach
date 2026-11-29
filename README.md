# LeetCode Coach

[![CI](https://github.com/SrikanthYelam/LeetCodeCoach/actions/workflows/ci.yml/badge.svg)](https://github.com/SrikanthYelam/LeetCodeCoach/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A personalized LeetCode practice recommender built with .NET 10. Instead of LeetCode's Daily
Challenge or tag filter, it picks a problem based on *your* practice history: patterns you're weak
at, problems you've failed, difficulty progression, and how long it's been since you touched a
given pattern.

You solve problems on leetcode.com as usual, then log the outcome back here (`POST /api/practice`).
That self-reported log drives the scoring. A natural-language request (e.g. "sliding window problem
for counting subarrays instead of length") is interpreted by OpenAI and matched against LeetCode's
live catalog.

![LeetCode Coach web UI: today's pick targets a weak Sliding Window pattern, with the reasoning shown and alternatives below](docs/screenshot.png)

**Highlights**

- Additive scoring engine — seven independent `IRecommendationScorer`s, each explaining its part
  of the decision in plain language
- LLM used only to extract intent; every recommended problem comes from a real dataset or
  LeetCode's live API, so it can't hallucinate a problem or URL
- Clean Architecture (Domain / Application / Infrastructure / API), 80 xUnit tests
- Runs anywhere via Docker, or as a Windows Service with a daily toast reminder

## Why not just use LeetCode's tag filter?

A static pattern/difficulty filter is something LeetCode already gives you for free. The value
here only shows up once the app knows what you've actually attempted:

- **Weak-pattern targeting** — recommendations are weighted toward patterns where your logged
  success rate is low, not just the pattern you happened to ask for.
- **Failure follow-up** — a problem you didn't solve (or explicitly flagged to revisit) scores
  higher next time, instead of disappearing.
- **Difficulty progression** — repeated Hard failures in a pattern nudge you back to Medium;
  strong Easy/Medium performance nudges you up.
- **Already-solved filtering** — solved problems are excluded automatically unless you've flagged
  them for revisit.
- **"Today's problem" with no input** — with zero history it falls back to a deterministic
  rotation; once you've logged a few attempts, it picks your weakest or most-neglected pattern.
- **Snooze** — hide a problem until a date you choose, then have it come back as today's pick.

## Getting started

### With Docker

```bash
docker build -t leetcodecoach .
docker run -p 8080:8080 -v leetcodecoach-data:/data leetcodecoach
```

Open `http://localhost:8080/`. Practice history lives in the `leetcodecoach-data` volume, so it
survives rebuilds. To enable natural-language requests, add `-e OPENAI_API_KEY=...` to the
`docker run` command.

### With the .NET SDK

**Prerequisites:** .NET 10 SDK.

```bash
cd src/LeetCodeCoach.Api
dotnet run
```

Open the URL `dotnet run` prints for the web UI; Swagger is at `/swagger` in development. On first
run this creates `leetcodecoach.db` (SQLite) next to the app and seeds it from
`Infrastructure/Data/problems.seed.json`. Set `Database__Path` to store the file elsewhere.

Natural-language requests need an `OPENAI_API_KEY` environment variable; everything else
(pattern/difficulty recommendations, practice logging, the UI) works without one.

### As a Windows Service with a daily reminder

See [docs/windows-service.md](docs/windows-service.md).

### Running tests

```bash
dotnet test
```

## Architecture

Clean Architecture, four layers plus tests:

```
LeetCodeCoach.sln
├── src/
│   ├── LeetCodeCoach.Domain          # Problem, PracticeAttempt entities; Difficulty enum
│   ├── LeetCodeCoach.Application     # Interfaces, models, recommendation scoring engine
│   ├── LeetCodeCoach.Infrastructure  # EF Core + SQLite, JSON dataset, LLM/, ExternalServices/
│   └── LeetCodeCoach.Api             # ASP.NET Core Web API — controllers, DTOs, wwwroot UI
└── tests/
    └── LeetCodeCoach.Tests           # xUnit — scoring, history aggregation, service behavior
```

Domain and Application have no dependency on ASP.NET Core, EF Core, or any specific data source —
`IProblemRepository` and `IPracticeHistoryRepository` are the only seams Infrastructure fills in.

### Recommendation pipeline

```
Request (pattern / difficulty / free-text input, or nothing)
    → if `input` is set: OpenAI extracts {patterns, keywords, excludeKeywords, difficulty},
      then LeetCode's live catalog is searched for real matching problems (cached locally so
      practice logging keeps working) — any failure here falls back to the branch below
    → candidate problems (by pattern, or full local dataset)
    → exclude already-solved (unless flagged for revisit)
    → score each candidate via IRecommendationScorer implementations:
         PatternMatchScorer, DifficultyMatchScorer,
         PatternWeaknessScorer, RecencyScorer,
         FailureHistoryScorer, DifficultyProgressionScorer,
         KeywordRelevanceScorer (only active when `input` produced keyword hints)
    → rank, pick best + alternatives
    → compose an explanation from whichever scorers contributed
```

Scorers are independent and additive — new ones can be registered without touching existing ones
(see `Application/Recommendation`). The LLM only ever extracts intent; it never picks or invents a
problem — the actual candidates always come from either the local dataset or LeetCode's live API,
never from the model's own text.

More detail in [docs/design-notes.md](docs/design-notes.md): natural-language requests and their
fallbacks, why today's pick doesn't repeat forever, snooze semantics, schema management, and the
problem dataset.

## Web UI

`http://localhost:<port>/` serves a small built-in UI: get a recommendation, click through to
LeetCode, then log what happened (solved/failed, attempts, confidence, notes, whether to revisit) —
which is exactly what feeds the next recommendation. History entries can be edited or deleted,
recommendations have snooze buttons, and "Next recommendation" cycles through the alternatives
without logging anything — same idea as the toast's own "Next recommendation" button (see
[docs/windows-service.md](docs/windows-service.md)). When the current pick is an overdue snooze
reminder, that button becomes "Ignore — show next recommendation" and actually clears the
reminder instead of just skipping past it for now (see
[docs/design-notes.md](docs/design-notes.md)). It's a static page (`Api/wwwroot/`) served by the
same API — no separate frontend project or build step.

## API

### Recommendations

| Method | Route | Body | Description |
|---|---|---|---|
| POST | `/api/recommendations` | `{ "pattern"?, "difficulty"?, "input"? }` | Recommend a problem, scoped to a pattern/difficulty and/or a natural-language `input` |
| GET | `/api/recommendations/today` | — | Recommend based on your weakest/most-neglected pattern (or a rotation if you have no history yet) |

Response shape:

```json
{
  "problem": { "id": 424, "title": "...", "difficulty": "Medium", "patterns": ["Sliding Window"], "url": "https://leetcode.com/problems/..." },
  "reason": "Recommended because it targets your weak Sliding Window pattern (33% success)...",
  "alternatives": [ { "...": "..." } ],
  "isDueReminder": false
}
```

### Practice history

| Method | Route | Body / Query | Description |
|---|---|---|---|
| POST | `/api/practice` | `{ problemId, solved, attempts, timeTakenMinutes?, usedHint, confidence?, notes?, shouldRevisit }` | Log the outcome of a practice attempt |
| PUT | `/api/practice/{id}` | `{ solved, attempts, timeTakenMinutes?, usedHint, confidence?, notes?, shouldRevisit }` | Edit an existing attempt (everything but which problem it's for) |
| DELETE | `/api/practice/{id}` | — | Remove an attempt |
| GET | `/api/practice/history?problemId=` | — | Full history, optionally filtered to one problem |
| GET | `/api/practice/weak-patterns` | — | Per-pattern solved/failed/success-rate breakdown, weakest first |
| GET | `/api/practice/stats` | — | Overall totals (attempts, solved, failed, distinct problems) |

Every `POST` creates a new, independent attempt row rather than replacing one — logging the same
problem multiple times (e.g. a Heap approach today, a Binary Search approach next week) is
expected and fully supported. Use `Notes` to record which approach each entry was.

### Problems

| Method | Route | Description |
|---|---|---|
| GET | `/api/problems` | All problems in the dataset (used by the UI to populate the pattern picker) |
| POST | `/api/problems/{id}/snooze` | Body `{ "days": 1-90 }`. Hide the problem from recommendations until then, then bring it back as today's pick |
| DELETE | `/api/problems/{id}/snooze` | Clear a snooze/due reminder outright ("Ignore") — no-op if there isn't one |

## Status

- **Phase 1** — Web API, SQLite, problem dataset, pattern/difficulty filtering, basic scoring. Done.
- **Phase 2** — Practice history logging, weak-pattern detection, difficulty progression,
  already-solved filtering. Done.
- **Phase 3** — Natural-language understanding (OpenAI) + live LeetCode search, a built-in web UI.
  Done.
- **Snooze / remind-me-later** — a manual, per-problem form of spaced repetition. Done.
- **Phase 4+** — Automatic spaced repetition (scheduling reviews of failed problems without you
  asking), progress dashboard, personalized learning paths. Not yet built.

## License

[MIT](LICENSE)
