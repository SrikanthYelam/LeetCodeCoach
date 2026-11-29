# Design notes

## Natural-language requests

Instead of (or alongside) `pattern`/`difficulty`, `POST /api/recommendations` accepts free-text
`input`:

```json
{ "input": "sliding window problem for counting subarrays, instead of length" }
```

OpenAI (via `Microsoft.Extensions.AI`'s provider-agnostic `IChatClient` — swapping providers later
is a DI registration change, not a rewrite) extracts `{patterns, keywords, excludeKeywords,
difficulty}` from the request, constrained to this app's fixed pattern vocabulary so it can't
invent an unsupported category. That intent is then used to search LeetCode's own live catalog
(its public, unofficial GraphQL API — anonymous access works for non-premium problems) for real
matching problems, which get cached locally so practice logging works on them like any other
problem. The deterministic scoring pipeline picks the final recommendation from those real
candidates — the model never picks or invents a problem itself.

This is opt-in and additive: omitting `input` behaves exactly as before, with no added latency or
external calls. When `input` is set, expect it to be noticeably slower (an LLM call plus several
live HTTP round-trips to LeetCode) and to vary somewhat between runs, since it depends on two
external, non-deterministic services. If OpenAI is unreachable, the pattern has no LeetCode tag
equivalent (only "Intervals" currently, which isn't a real LeetCode tag), or the live search
fails or finds nothing, the request automatically falls back to the local dataset — the reason
text says so when it happens.

## Why doesn't today's pick repeat forever?

Once you have any practice history, `GET /api/recommendations/today` picks your single weakest (or
most-neglected) pattern and scores candidates within it deterministically — same success rate,
same recency, same difficulty progression every time. If you don't log an outcome, nothing about
your history changes, so the same weak pattern gets targeted again tomorrow. This isn't a bug; it's
what "based on your actual history" means when the history hasn't changed. Note too that
`FailureHistoryScorer` deliberately *boosts* a problem once you've logged a failed attempt on it
(to resurface things you didn't finish), so logging a failure without solving it tends to bring it
back more insistently, not less.

Within that targeted pattern, though, candidates routinely tie on score — every per-problem signal
(chiefly `FailureHistoryScorer`) has nothing to go on until you've logged an attempt on *that
specific* problem, so a pattern you haven't touched individually scores every one of its problems
identically. Earlier, ties were always broken by the lowest problem id, so a skipped day (or
solving it on leetcode.com without logging it back here, which this app has no way to see — see
below) meant the literal same problem forever. Ties are now broken by rotating through the tied
group, ordered by id, indexed by day-of-year — stable within a day (calling `/today` twice today
still agrees), but a different, equally-valid candidate surfaces on a day you don't log anything,
cycling back around once you've seen them all. It's still fully deterministic and explainable
(reproducible for any given day), just not frozen on one problem indefinitely.

This app has no integration with leetcode.com itself — no browser extension, no polling of your
submissions there. Solving (or just viewing) a problem on leetcode.com is invisible to it; the only
thing that updates its picture of you is `POST /api/practice`, logged back here.

To get something else, there are three options, deliberately different in how long they last:

- **"Next recommendation"** (web UI, and the toast's own "Next recommendation" button) is a
  this-session skip: nothing is persisted, so an unlogged, skipped problem can still resurface
  later. On the web page it's purely client-side, cycling through the alternatives already
  fetched. The toast has no session to hold that state in — each click is a fresh process — so the
  ids already shown are round-tripped through the `leetcodecoach-next://` link itself (same
  pattern as the snooze links), and it keeps going until the alternatives run out, at which point
  it says so instead of repeating one you've already seen.
- **Snooze** ("Remind me in 3 days / 1 week" in the web UI, or the same buttons on the daily toast)
  is persisted: `POST /api/problems/{id}/snooze` with `{ "days": 1-90 }` hides that problem from
  every recommendation until the date passes. It is then **due**, and `GET
  /api/recommendations/today` returns it as the pick ("You asked to be reminded about X today",
  `isDueReminder: true` in the response), with the regular pick still one skip away. A due
  reminder keeps coming back — bypassing normal scoring entirely — until you log an attempt on the
  problem, snooze it again, or ignore it (below); nothing happens automatically, so a reminder you
  take no action on doesn't silently vanish, but also doesn't resolve itself. Snoozing again
  replaces the earlier snooze. While snoozed, a problem is only hidden from suggestions —
  searching for it by name still finds it, and so does a pattern with no other candidates left.
- **Ignore** (the same "Next recommendation" button becomes "Ignore — show next recommendation"
  when what's showing is a due reminder, in both the web UI and the toast) clears the snooze
  outright via `DELETE /api/problems/{id}/snooze`, then shows a fresh recommendation. This is the
  one that actually stops a due reminder from coming back tomorrow: clicking "Next" past a due
  reminder without clearing it does nothing to the underlying snooze, so skipping it ten days in a
  row still shows the exact same reminder on day eleven. Unlike logging an attempt, it doesn't
  require pretending you solved or failed it; unlike re-snoozing, it doesn't just push the same nag
  further out — the problem just goes back to being scored like any other, unflagged candidate.

## Database schema management

The schema is created via `EnsureCreated()`, not EF migrations, and `EnsureCreated()` never adds a
table to a database that already exists. Now that the database holds real practice history it
can't just be deleted, so tables added after the first release (currently `ProblemSnoozes`) are
created idempotently at startup by `Infrastructure/Database/SchemaUpgrader`. Changing an
*existing* table still needs real EF migrations — and before any schema change on a database you
care about, copy `leetcodecoach.db*` somewhere safe first (`install-service.ps1` never touches the
database file, but a bad change could).

## Problem dataset

`Infrastructure/Data/problems.seed.json` — a local, hand-curated set of 177 well-known LeetCode
problems (Blind 75 / NeetCode 150-style coverage) spanning all supported patterns (Sliding Window,
Two Pointers, Binary Search, DFS/BFS, Backtracking, Dynamic Programming, Greedy, Monotonic
Stack/Queue, Heap, Union Find, Trie, Graph, Intervals, Prefix Sum, Hash Map, Linked List, Binary
Tree, BST), with enough problems per pattern for weak-pattern scoring and difficulty progression to
have real signal to work with. LeetCode URLs are generated from each problem's slug, not
hand-typed. Swapping this for a live API or a larger dataset only requires a new
`IProblemRepository` implementation.

> This dataset was authored from general knowledge of well-known LeetCode problems, not fetched
> live or verified against LeetCode at write time — if you spot an inaccurate id/slug/difficulty,
> it's a data fix in this one file, not a code change.
