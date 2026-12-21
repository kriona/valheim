---
name: kri-vv-triage-testlog
description: Finds suspected bugs in Viking Villages test runs (BepInEx\VikingVillagesTestLog) - the runs named, or every run not yet triaged - and their costs to performance - and lists them with evidence and a suggested fix in scratchpad\VikingVillages\Test Runs\, a file per run, for the user to prune, beside a daily summary of each city profession and each game day. Then `/kri-vv-triage-testlog fix` (or `fix commit`, a commit per fix holding only that fix's changes) has a subagent per issue fix it, add logging or rule it out, across every triage file with open issues. Use for triaging or finding bugs in test logs or last night's runs, or fixing triage files' issues
---

# Triage a test run

The user leaves the game running overnight with `vv_testlog start`, often several runs at once, and wants each run's file turned into a list of suspected bugs, then the ones they keep looked into and fixed. That's two parts, run on separate requests:

- **Triage** writes a list per run and stops, so the user can prune them - for a request to look over, triage or parse runs, or this skill with runs' names or nothing
- **Fix** works through what's left of the lists - for a request to fix the issues or work through the lists, or this skill with `fix` (and `commit` when they want commits)

## The run's files

- Runs are saved in `C:\Program Files (x86)\Steam\steamapps\common\Valheim\BepInEx\VikingVillagesTestLog\`, named after the biome of the village, numbered after the first in each biome (`Swamp.log`, `BlackForest-2.log`)
- Triage the runs the user names. With none named, triage every run in the folder not triaged since it was last written - one with no `triage-<run>-<yyyyMMdd-HHmm>.md` in `scratchpad\VikingVillages\Test Runs\` stamped after the run's file was last written, since a deleted run's name can come back. Leave out a run that may still be going - no `Ended:` line at its end and written to in the last 10 minutes - and say so. With no run left to triage, say so and offer the newest
- `VikingVillages\Debug\TestLog.cs` says what a run writes. Each line is `[Level] [real time day N game time] Kind: ...`, or `[Level] [real time unknown] Kind: ...` when written outside a world - the run's last lines when it ends as the game closes, which the overview shows as "outside a world" - and lines without a stamp continue the one above (a stuck viking's trace, an exception's stack). Warning lines are the code's own judgment that something went wrong, and Info lines are what happened
- A position is written as `(x z y)`, the order the game's `goto` command takes, so its first two numbers can be pasted after `goto`. Write every position the same way in what triage writes - the triage file, the daily summary's `## In short` and replies - including a place on the ground alone as `(x z)`
- Every kind of line is written by code you can find, by grepping `VikingVillages\` for its start (like `"Stuck: "`) - that's where to learn when it's written and what its fields mean. The logging grows all the time, so trust the code over this skill when they disagree
- A snapshot every 15 minutes is followed by the totals, which count from the start of the run - so the last block covers all of it
- Some lines are easy to misread. As the code stands, a `Stuck:` line is written once for each job, so a viking whose job keeps starting over writes one each time - 137 of them can be one viking in one spot. A `Hungry:` warning means none of the chests that viking can use holds food it can eat, not that the village has none. And vikings eat only when wounded while the chests hold fewer than three foods for each of them (`SpareMeals` in `VillageLife.cs`), so few meals eaten isn't hunger on its own

## Triage

What triage writes goes in the repo's `scratchpad\VikingVillages\Test Runs\` folder, which git ignores - not the session's own scratchpad directory - so the user can open it and a later session can pick it up. Make the folder when it isn't there yet

Each run gets the steps below and a triage file of its own. With one run, do them yourself. With more, spawn a general-purpose subagent per run, all in one message (up to 6 at once, starting more as those finish), so no run's overview crowds out another's, each with this prompt:

````
Read .claude/skills/kri-vv-triage-testlog/SKILL.md and do its Triage part's numbered steps for the run <full path to the log>, writing its overview, daily summary and triage file where it says. Read the repo's CLAUDE.md too. Don't change any other file. Other runs are being triaged at the same time, each by its own agent, so stay on this one. Report the triage file's and the daily summary's full paths, each issue's title with its suggested fix in a line, most harmful first, and the "Outside this repo" lines
````

Once they're all back, tell the user as below. Where issues from different runs look like one problem - the same kind of line, job and kind of place - say so, since the fix part investigates them together

1. Get the overview, saving it to that folder: `python -P .claude/skills/kri-vv-triage-testlog/scripts/overview.py [name or path] > "scratchpad/VikingVillages/Test Runs/overview-<run>.txt"`. It's more than a command's output shows at once, so Read the file - all of it, as it's built to be read whole. It has how the run started and ended, the build of the mod it ran, each kind of line with its count and its first and last lines, the exceptions, who and where each kind is most about with what they were doing, the jobs and the reasons the lines give, each viking's lives, a row per snapshot with every hitch's game time, how the game ran for the performance pass (step 5), the villages and the totals at points through the run, each village's resources at the start of each game day, whether each village fed itself each game day, each city profession's workdays by game day, the longest stretches with nothing written, and the last totals
   - Write the daily summary beside it, stamped as the triage file will be: `python -P .claude/skills/kri-vv-triage-testlog/scripts/daily.py [name or path] > "scratchpad/VikingVillages/Test Runs/daily-<run>-<yyyyMMdd-HHmm>.md"`. It's a Markdown document for the user: a section for each city profession across every game day - a row a day with its workdays, minutes at work and the share with no work, its jobs and what it made, then the whole run's jobs, output, kills and the workdays that fell behind - then a section for each game day as a whole - whether each village fed itself, each city's coins in and out and what for, each city's work orders against what got done, how well each of its watch shifts kept their posts, its resources, deaths, newcomers, warnings, how the game ran, the day's workdays by profession and what the main totals grew by. Each section starts with an `In short:` line, and a profession is marked behind for a large share of its time at work with no work, workdays with no time at work, or for one that makes something, workdays at work making nothing - leaving out the workdays the run's start or end cut short. Grep it for `^In short` and read the sections those point to, alongside the overview's workdays and food. Its `## In short` near the top is left for step 8
2. Read `references/known-patterns.md`, the patterns already looked into that aren't bugs. Leave them out unless the run shows what the entry says would make one a bug after all
3. See what may be fixed already, in the overview's Build section - the commits to the mod since its DLL was written, which the run may not have had. A commit that adds or rewords a log line settles it: when the run has the new line, the build had the commit. Name a commit that looks like it fixes an issue in that issue, rather than leaving the issue out, since only the next run can tell
4. Look for what's off. These are the signals worth chasing, roughly from what hurts most:
   - Exceptions from this repo's code - a `VikingVillages.` or `Kriona.` frame anywhere in the stack. Ones from other mods or the game go under "Outside this repo"
   - Deaths that shouldn't happen - falls, drowning, vikings or players, poison or burning in the village, deaths with no raid on, the village emptying (vikings loaded falling to 0 in the snapshots and staying there)
   - Vikings trapped or getting nowhere - `Stuck`, `Twitching`, `Hop`, `Climb` and `Loot` lines piling up for one viking or one place, the same viking in the same spot snapshot after snapshot, `Under` the ground
   - Vikings going without - `Hungry` for long or while the chests hold food, no bed, jobs that start and end at once (`Churn`), jobs mostly stopped before they finish (set `Jobs started` against `Jobs stopped before finishing` and `Jobs finished`, job by job)
   - Food stores running down - `Food low:` warnings and how long until each village has enough again, the jobs its vikings spent those minutes on (`Minutes while food was low, by job`), each village's `Food flow` per snapshot and per day (`Food, net by village and day`) to see which flows outweigh the rest, hunts and forages that came back empty (`Food runs, by how they ended`) and the food `Quest:` lines say was packed. The ledger only sees what passes through this client, so another player's chest use is missing from it
   - A village that can't feed itself - the overview's food by village and game day, from the `Food day:` lines: what its own work made against what it used, for food and raw food, what it bought, and the day's verdict. In a city, food is only its meals - what the snapshot's meals count, its vikings' own food included until it's eaten - and the rest of what's edible, like raw onions, counts with raw food. Days drawing down its stores one after another, or kept up only by buying, mean it won't last on its own - set them against the food it had left and the jobs that should bring food in (Hunter, Farmer, Forager, Chef, Baker)
   - A city spending its coins faster than it earns them, or earning them in a way it shouldn't - the overview's gold by village and game day, from the `Gold day:` lines: the coins in, out and net, the coins it held as the next day began and the part of their change the noted flows don't account for (`not noted`), with the day's `Gold flow on day` line naming each flow and what it was for, like `sold to traders 800 (Ruby 600, Amber 200)` or `spent on quests 380 (TradeFood 380)`, and the run's `Gold in, by village and flow` and `Gold out, by village and flow` totals. A net falling day after day means the treasury will run dry - set it against what the coins went on, and the quests and trades that should bring them in. A large `not noted` points at a flow the ledger misses, though it also holds coins carried off on quests still under way, coins dropped by kills in the city and another player's moves
   - Professions not getting their work done - the overview's workdays by profession and game day, from each city viking's `Workday:` line as it goes to bed: a high share of its time at work with no work (Idle, Stroll and the like), workdays with no time at work, or a profession that should make something (Hunter, Woodcutter, Forager, Farmer, Chef, Baker, Brewer, Smith, Weaver) at work but making or bringing in nothing. The Watch, Farm Guard, Merchant and Tavernkeeper show their work as time on their jobs (WatchPost, Guard, MindShop) rather than items. What a workday made counts only what was counted while the viking's village life ran, so a kill made in a fight shows under `killed` but an item counted from a game patch doesn't. A Farmer, Farm Guard, Chef or Baker whose work isn't done as their work time ends works late, writing `City: ... works late` and `City: ... stopped working late at ... after ... game hours, work done` or `work left` - the totals count each by profession and how it ended (`ended unseen` when the viking was unloaded or another game took over first) and its game hours. Working late most days, for hours, or ending with work left names a profession that can't keep up in its work time
   - A city's work orders left undone - the daily summary's orders for each city and game day, from the `Orders day:` lines (`CityOrderLog`): the most each order asked for at once against how much its Vikings did, the profession it's for, how many times it opened and closed, the longest it stayed open in game hours, whether it was still open as its profession's work ended and how long it had been open if it still was as the day ended. An order done far short of what it asked for, open as work ended or open for most of a day, day after day, names the profession that fell behind and what it lacked the time or makings for - set it against that profession's workdays. An order open many times over a day is one its Vikings keep meeting as the need comes back, which is fine. The hours a city wasn't loaded here are left out of how long its orders stayed open, and its line says how many there were. A Make order done past what it asked for is food cooked while the order was open, so it isn't a fault on its own
   - A city's watch left short-handed - the daily summary's watch for each city and game day, from the `Watch day:` lines (`CityWatchLog`): for each shift, while its watch was on by its schedule, how many of its Watch vikings were on watch on average of the 6 it should have (at a post or on a round, holding a place in a raid, working the gates or guarding a Farmer), the fewest at once, the share of the time with fewer and how many were at work at all. A shift short for a quarter of its watch or more is marked short-handed. Fewer at work than on its roll means its vikings were late, asleep or dead - set it against the deaths and the `Watch left unrelieved` totals - and at work but not on watch names the jobs that took them away, in the Watch's workdays. It sees only the vikings this client runs, so a run with another player in the city can read short
   - Resources used faster than they're made, or piling up - the overview's resources by village and game day, a row per item with its count at the start of each day, its change since the day before and its change without what the local player moved in or out (`own`). An item falling day after day on its own - wood, ore, coal, seeds, arrows - is being used faster than the village makes it, and will run out, which matters most for what the jobs and quests need. One climbing day after day with no use, or the whole village's count growing without end, is piling up - chests filling, a job making more than anything takes. Set them against what the vikings did that day (the totals, `Quest:` lines, the food flow), and against the quest or job that should be bringing the item in, when there is one. Only the local player's chest moves, drops and pickups are left out of `own`, so another player's count as the village's own, and a village is counted only once it's wholly loaded, so a day it wasn't loaded is folded into the next count
   - Things lost or never done - loot despawning and why it was left, things given up on that lie on open ground, `Couldn't reach, by thing` naming village pieces like chests or stations, work that never happens, `Hive:` errors for a beehive not making honey (`Beehives not making honey, by why`) - a city's Brewery's hives are built from its blueprint, so one too covered for its bees is a blueprint for the user to change, with the line naming what covers it
   - The village's setup at the start - warnings like `Found no room for`, upgrades left missing
   - Objects, ZDOs or items lying climbing through the run, and quiet stretches that shouldn't be there
   - Numbers that look wrong for the run's length or biome, totals that stop growing or climb too fast (the overview's totals through the run), and totals worse than an earlier run's - of the same biome when the folder has one, or else any, minding what the biome changes
5. Then make a pass with an eye on performance, from the overview's Performance section - what the run cost the game rather than what the vikings did. Every viking's AI runs on the machine that owns it, so what the mod's code costs, every player pays in frames. The run times where each frame goes (`VikingVillages\Debug\PerfLog.cs` and `TestLogSlow.cs`): each snapshot's `Perf:` lines give the vikings' AI's milliseconds a frame and a second, the garbage collections and the managed heap, then the 30 costliest sections, every part of a viking's update before its AI (the `Before the AI` group) and the 20 sections that allocated the most; a `Slow:` line names a single update over 10ms with its slowest parts, or a game list over 50ms; a `Hitch:` line says how much of a long frame went on the vikings' AI and the pieces' wear and support; and `City timing:` lines time the steps of building a city. Sections nest - a job's tick inside the viking's village life, inside its AI update, inside the game's list - so their times overlap, and the innermost names the cause. Look for:
   - The frame rate sliding, or the vikings' AI taking a large share of a frame - at 60 fps a frame has 16.7ms, so the vikings' AI averaging several milliseconds a frame, or tens at most, is worth chasing. Set it against the vikings loaded: the same vikings costing more as the run goes on is something growing. The AI updates at a fixed rate, so read growth in its milliseconds a second - its milliseconds a frame climb with the same work when the frame rate falls
   - The costliest of the mod's own sections (those not marked `(game)`), and where their time goes: calls a second against the vikings loaded - a check or finder run hundreds of times a second for a few dozen vikings is work done every frame that a timer or a cache could do now and then - and milliseconds a call, against the sections around it
   - Spikes - a section whose worst is tens of milliseconds while its average is a fraction of one is a frame doing a big job at once (picking a job by scanning every piece, a path search, a step of a city's build) that could be spread over frames, cached or bounded. The slow single updates name these with the viking's job and the parts it took its time in - the same job, finder or part again and again through the run is one issue
   - Sections climbing from the first third of the run to the last, most of all in milliseconds a call while calls a second hold steady - a list, cache or search growing without end. Calls a second climbing with it is more work or more vikings, which may be fine
   - Allocations - the mod's sections allocating a lot a second or kilobytes a call (LINQ, lambdas that capture, new lists, strings built outside a log gate) make the garbage collections. Collections every few seconds are worth chasing, and the managed heap in use climbing snapshot after snapshot without dropping back may be a leak
   - Hitches the mod made - tens of milliseconds of the vikings' AI in a hitch, or a slow update of a viking at the same moment. One with little of the vikings' AI, at the start, with no vikings loaded or with a garbage collection is the game loading or collecting, unless the mod's allocations made the collection. The daily hitch in `references/known-patterns.md` isn't an issue
   - Something done once taking too long in one frame - a `City timing:` step over 100ms in one frame
   - The vikings' AI per viking and the costliest sections against an earlier run's, of the same biome when the folder has one - a section that grew since then may name a recent commit
   - Leave out what only a test run pays: `Mod update: log lines` and anything gated on `TestLog.On` cost players nothing, so file them only when they skew the run's numbers. The game's own lists hold the vikings' updates, so a game list's cost is the mod's only where the mod's sections inside it, or what the mod spawns (objects, items lying, effects), account for it

   File what you keep as issues like the others, each title starting "Performance:", ranked by what it costs a player - a hitch or a falling frame rate harms more than a few milliseconds a second
6. Check each candidate before filing it: grep for its lines with `-n` and some context, read a few in full, and pick the ones that show it best. Merge candidates that are one problem seen several ways (a viking stuck by their bed and hungry there is one issue). When the vikings do what the README says they should but it turns out badly - a rule that lets the village die out over and over - file it anyway, quoting the rule and saying it may be by design, so the user decides
7. Suggest a fix for each issue you keep. Read the code that writes its lines and the job or rule behind them - grep `VikingVillages\` for the line's start - long enough to name the likeliest cause, with file:line, and the change that would fix it. This is a first guess for the user to judge and the fix part's investigation to test, not a settled cause, so keep it to a short read per issue rather than tracing every path. Name the other possible causes when there's more than one, and when only the log can tell them apart, suggest the logging that would. A commit since the build that looks like it fixes the issue is its suggested fix
   - For a performance issue, read the code the section times - grep `VikingVillages\` for its name in a `PerfLog` call (like `"doors: route: the viking's rooms"`), or the job's class for a `Job tick`, `Pick job` or `Begin job` section - and name what costs: loops over every piece, chest or viking, physics queries, `GetComponent` or a search of the scene in a loop, a path search on every call, allocations. The change keeps what the vikings do the same - caching, checking less often, spreading the work over frames, bounding a search, reusing lists - and says what it could change, like how soon a viking notices something. When the sections are too coarse to say where the time goes, the suggested fix is finer sections inside it (`PerfLog.Next` with the group of the sections around it)
8. Write the triage file, then the daily summary's `## In short`, replacing its "Not written yet" paragraph with a few lines for the user: which professions kept at their work and which fell behind, and on which days, whether each village fed itself and how long its food would last, and the days that went worst and why - each with the triage file's issue number where one covers it. Then tell the user, as below

### The triage file

Write it to `scratchpad\VikingVillages\Test Runs\`, named `triage-<run>-<yyyyMMdd-HHmm>.md` (like `triage-Swamp-20261125-1915.md`), always as a new file. Lay it out like this:

````markdown
# Triage of Swamp.log

- **Run:** C:\Program Files (x86)\Steam\steamapps\common\Valheim\BepInEx\VikingVillagesTestLog\Swamp.log
- **Village:** Karlsby at (5238 1639 31), in the Swamp
- **Ran:** 2026-11-25 07:16 to 18:30, 674 minutes, game day 37 08:04 to day 59 15:48, ended by the command
- **Mod built:** 2026-11-25 07:14 - commits since: 909c685 Make vikings tire and drown while swimming, ...
- **Daily summary:** daily-Swamp-20261125-1915.md

To leave an issue out, delete its section or set its Status to skip. A Notes line under the Status steers its investigation. Then run `/kri-vv-triage-testlog fix` to fix the rest, or `/kri-vv-triage-testlog fix commit` to commit each fix too

## 1. Two vikings stuck for hours beside the east house

Status: open

**Suspected issue:** ...

**Evidence:**
- `Swamp.log:1130` `Stuck: Aldis the Far-Travelled at (5277 1647 34) of the village at (5238 1639 31) has stood still for 180s at its job: Rest on bed, on the way, ...`
- 274 of the 322 `Stuck:` warnings are around (5280 1640), by Aldis the Far-Travelled (141) and Thjodhild (137) - the overview's who and where
- Totals: `Stuck, by job: 322 - Loot 179, Eat 137, Rest 4, Repair 1, Torch 1`

**Why it looks off:** ...

**Suggested fix:** ...

## Outside this repo

- ...

## Looked at, seems fine

- ...
````

- Rank the issues most harmful first, numbered from 1, and keep each to what one investigation can settle - split unrelated problems, merge one problem's symptoms
- Evidence is what the user and the investigator check the claim against. Quote the lines that show it, trimmed to what matters, each with its line number like `Swamp.log:530`. Give counts with where they came from (the overview, a grep, a totals line), and name the vikings and places. Three to six quotes is usually plenty - for a long string of similar lines, quote the first and the last and give the count
- **Why it looks off** says what you'd expect to see instead, which is what the investigation tests
- **Suggested fix** gives the likeliest cause with file:line and the change, from step 7 - or the commit since the build that may fix it, or the logging that would tell the possible causes apart. Mark it as a guess when the code doesn't settle it
- A performance issue's Evidence quotes the `Perf:`, `Slow:` and `Hitch:` lines and the rows of the overview's performance tables that show it, and **Why it looks off** says what it should cost instead - like a check run once a second for each viking, or a frame's vikings' AI held under a few milliseconds
- **Looked at, seems fine** lists the signals you checked and why each is fine, a line each, performance ones included, so the user sees what was covered and can move one up to an issue

### Tell the user

For each run, give the triage file's and the daily summary's full paths, each issue's title with its suggested fix in a line, most harmful first - the performance issues among them - and anything outside this repo. Then name the issues that look like one problem across runs, and the runs left out as still going. Then ask them to look the files over - deleting an issue's section or setting its Status to skip leaves it out, and a Notes line steers its investigation. When they're ready, `/kri-vv-triage-testlog fix` fixes the rest in every triage file, and `/kri-vv-triage-testlog fix commit` commits each fix too

## Fix

### Before starting

- Find the triage files - the ones the user names, or else every `triage-*.md` in `scratchpad\VikingVillages\Test Runs\` with an issue whose Status is open or missing. With none, ask for a path
- Read each again, as the user may have changed it. Work on the issues whose Status is open or missing, leave out those set to skip or anything else, and pass each one's Notes on to its investigator
- Find each run's overview and daily summary beside its triage file, or make them again as in the Triage part's first step, for the investigators to start from
- Match up issues from different runs that are one problem - the same kind of line, job and kind of place, or the same suggested fix. One investigator takes them together, with every run's section, log and overview, and its Status goes in each triage file
- Commit only when the user asked for commits in their own request - `fix commit`, or asking in words. CLAUDE.md says never to commit unless asked, and this skill's steps aren't the user asking. Without that, every change stays in the working tree
- Note the branch (`git branch --show-current`) and run `git status --porcelain`, keeping its output - the files it lists hold someone else's changes, as below

### Investigate side by side

Spawn a general-purpose subagent per issue, all in one message (up to 6 at once, starting more as those finish), each with the brief in `references/investigate.md`. Investigating only reads, so they can run side by side. The changes come after, one at a time, so no build trips over another fix's half-made edits and each fix lands in a commit of its own

### Change one thing at a time

Go through the triage files oldest run first, and each one's issues in order. For each investigator whose verdict is bug or needs logging:

1. Run `git status --porcelain` and keep its output, so what this change adds shows against what was already there. Then send it the go-ahead from `references/investigate.md` with SendMessage (fetch it with ToolSearch `select:SendMessage` when it isn't loaded). Each go-ahead is one change: its fix for the issue first, then each other bug it found, each after the one before is committed
2. Check what it changed with `git status --porcelain` and `git diff HEAD -- <file>` on each file it names. All of it should be this change, following CLAUDE.md - style, docblocks, LOGIC.md and JOBS.md when what the vikings do changes, tests where they make sense. Send it back with what's wrong when it isn't
3. If the session guard denied its build or tests, or they failed and it couldn't fix them, stop - don't commit it, and tell the user where things stand, since the next fix's commit would sweep it in when they share a file
4. When commits were asked for, commit it as in "Commit only this work" below. The message is one line, about 50-70 characters, saying what changed for the user or the code, without the cause or file names, and with no Co-Authored-By trailer - the user wants only their name on commits
5. Set the issue's Status in the triage file: `fixed (<hash>)`, `logging added (<hash>)`, or `fixed, not committed` or `logging added, not committed` with the files left and why. Replace its **Suggested fix:** with the investigator's - for needs logging, the fix for each possible cause, so the session that triages the next run can pick the one its logging points to

For a verdict of not a bug, send no go-ahead and set its Status to `not a bug`, replacing its **Suggested fix:** with the investigator's change for the user to decide on, or "none". When a later run is likely to show the same thing again, add it to `references/known-patterns.md` - how to recognize it, why it's fine, and when it would be an issue after all - and when commits were asked for, commit that last, on its own, the same careful way

### Commit only this work

Other Claude sessions may be editing, building and committing in this repo at the same time, in the same working tree, and the user may have changes of their own in it. A commit holds only what this skill's investigator changed for the one fix it's for, and nothing the skill does touches anyone else's changes

- Someone else's changes are in any file the starting `git status --porcelain` listed, any file that changed between the status taken before a go-ahead and the investigator's report without it saying it changed it, and any hunk in its files that isn't the change it described. Another session can edit a file while the investigator works, so check the hunks, not just the file names
- Before each commit, check that the branch is still the one noted at the start - if it changed, stop and ask the user. Then check each file to commit with `git diff HEAD -- <file>`, which shows everything the commit would take from it, staged or not. A file with any hunk that isn't this fix's is left out, and when the fix needs it, the whole fix stays uncommitted and is reported - never commit someone else's hunks along with it
- `git add` only the new files the investigator made, named one by one, checked as untracked in the status before its go-ahead. Never `git add -A`, `git add .`, `git add -u` or `git commit -a`
- Commit with the files named: `git commit -m "<message>" -- <file> <file> ...`, which takes only those files whatever else is staged, so other sessions' staged changes stay staged and out of it. Never commit without naming the files
- Check the commit with `git show --stat <hash>`, using the hash `git commit` printed, since another session may commit just after - it should list just the files named
- Never stash, reset, restore, check out, clean, rebase, amend or switch branches, and never undo or tidy a change that isn't this fix's - each would take or throw away someone else's work. A commit that went wrong is reported to the user, not rewritten

### Report

For each issue, a line or two: the verdict, what was changed or why it's fine, the suggested fix for one that needs logging or isn't a bug, and the commit's hash and message - or, for changes left in the tree, the files and a suggested message, noting fixes that share a file. Then the other bugs found along the way and what became of them, what was added to the known patterns, and anything left undone. Vikings are "they" in the report
