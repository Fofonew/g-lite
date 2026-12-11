---
name: review-pr
description: Review a pull request to G-Lite from someone else (gh pr <number>): bad intent, correctness, whether the description matches, style; build it and run its self-test in a throwaway copy; draft a short reply. Use when the user asks to review a PR.
---

# Review a PR

Read only: never push, comment, merge or post to GitHub. Draft the reply; the user posts it.

## 1. Get it

```
gh pr view <n> --json title,author,body,files,commits,additions,deletions
gh pr diff <n> > <scratchpad>\pr<n>.diff
git fetch -q origin pull/<n>/head:refs/remotes/pr/<n>
```

Diffs with reports or traces have very long lines: read them with `cut -c1-300` or per file (`git diff main...refs/remotes/pr/<n> -- <path>`).

## 2. Review

CLAUDE.md asks for an independent subagent with the diff and files. If launching one is refused, review inline and say so. Tell it not to build (step 3 does).

- **Bad intent**: network, processes, file or registry writes, telemetry, obfuscated data or binaries; any change to `.github/`, `app/build*.cmd`, `Updater.cs`, release or checksums. Device writes: only the features the PR claims, never firmware update (0x010A) or what CLAUDE.md forbids. Reports shouldn't add serials or names.
- **Correctness**: protocol code against its `docs/research/` note and the real report in `docs/reports/`; error paths (a `catch` that misses `TimeoutException`, a failure after a write that already took); what runs on timers (battery polling every 60 s and on tray hover: can it keep a device awake?). A refactor: are the other devices' `app/tests/*.txt` untouched (`git diff --stat main...refs/remotes/pr/<n> -- app/tests`)?
- **Description**: every changed file explained; claims (tried on a real one, traces unchanged) backed by the diff; CLAUDE.md, code-map and CHANGELOG lines not stale ("untried" after a real test). CHANGELOG credit `@name (#issue or #PR)`.
- **Style**: CLAUDE.md's conventions (C# 5, full names, no field shadowing, comments only for why or sources, no `·`); new files in `sources.rsp` and code-map; reports with a row in `docs/reports/README.md`; GPL sources as facts in `docs/research/` only.

## 3. Build and self-test

Ask first. Never `build-fast.cmd` or `build.cmd`: they stop the running G-Lite and install. Instead, in the scratchpad:

```
git -c core.autocrlf=false worktree add --detach <scratchpad>\pr<n>-wt refs/remotes/pr/<n>
cmd //c "<this folder>\build.cmd <scratchpad>\pr<n>-wt"
git -C <scratchpad>\pr<n>-wt status --short      # nothing changed: the traces match
```

- `core.autocrlf=false`: with CRLF the layout checks fail.
- If something fails, build `main` the same way (`main-wt`) before blaming the PR. Compare the exe sizes.
- Clean up: `git worktree remove --force` each copy.

## 4. Report

Verdict (merge / after changes / don't), then: bad intent found or not (and what was checked), bugs with `file:line` and fix, description mismatches, style nits, build result. Then, if asked, a very short reply draft: thanks, build result, numbered asks.
