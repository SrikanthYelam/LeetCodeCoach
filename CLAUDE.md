# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Working Principles

**1. Think before coding.** Don't assume, don't hide confusion, surface tradeoffs. State
assumptions explicitly; if uncertain, ask. If multiple interpretations exist, present them rather
than silently picking one. If a simpler approach exists, say so — push back when warranted. If
something is unclear, stop, name what's confusing, and ask.

**2. Simplicity first.** Minimum code that solves the problem, nothing speculative: no features
beyond what was asked, no abstractions for single-use code, no unrequested "flexibility" or
configurability, no error handling for impossible scenarios. If 200 lines could be 50, rewrite it.
Ask: "Would a senior engineer call this overcomplicated?" — if yes, simplify.

**3. Surgical changes.** Touch only what you must; clean up only your own mess. Don't "improve"
adjacent code, comments, or formatting; don't refactor things that aren't broken; match existing
style even if you'd do it differently. If you notice unrelated dead code, mention it rather than
deleting it. Remove imports/variables/functions that *your* changes made unused, but don't remove
pre-existing dead code unless asked. Every changed line should trace directly to the request.

**4. Goal-driven execution.** Turn tasks into verifiable goals and loop until verified: "add
validation" → write tests for invalid inputs, then make them pass; "fix the bug" → write a test
that reproduces it, then make it pass; "refactor X" → ensure tests pass before and after. For
multi-step tasks, state a brief plan as `[step] → verify: [check]` per step — strong success
criteria let the work proceed independently; weak ones ("make it work") force constant
clarification.