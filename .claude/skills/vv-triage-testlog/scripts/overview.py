"""
Prints an overview of a Viking Villages test run's file, for the vv-triage-testlog skill to start from - how the run
went, the build of the mod it ran and the commits since, how many of each kind of line it wrote and where in the file,
the exceptions, who and where each kind of line was about most, each viking's lives, the snapshots' numbers and hitches,
how the game ran - the costliest sections and those climbing, what allocated the most, the slow updates and the longest
hitches - the villages and the totals through the run, each village's resources and its progress toward its goals by game
day, whether each village kept itself fed each game day, each city profession's workdays by game day, the longest quiet
stretches and the totals it ended with

Usage:
	python -P .claude/skills/vv-triage-testlog/scripts/overview.py [log]

The log is a path, or the name of a run's file in BepInEx\\VikingVillagesTestLog like testlog-1 or testlog-2.log, or
with none given, the newest file there. The game is found from the ValheimPath environment variable, or --valheim, or the
default Steam folder
"""

import argparse
import collections
import datetime
import os
import re
import subprocess
import sys

defaultValheimPath = r'C:\Program Files (x86)\Steam\steamapps\common\Valheim'

# The repo, four folders up from this script
repoFolder = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', '..'))

# The folders the mod is built from, for the commits since its build
modFolders = ('VikingVillages', 'Shared')

# When the run started, from its header
startedPattern = re.compile(r'^Started: (\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)')

# A line the plugin wrote while the run was going, like "[Warning] [07:25:27 day 37 12:55] Stuck: ...", or with
# "unknown" for the game time when written outside a world, like the run's last lines as the game closes
entryPattern = re.compile(r'^\[(\w+)\] \[(\d\d):(\d\d):(\d\d) (?:day (\d+) (\d\d:\d\d)|unknown)\] (.*)$')

# A kind of line named before its first colon, like "Stuck" or "Given up"
kindPattern = re.compile(r'^([A-Z][A-Za-z ]{0,30}):')

# Who or what a line is about and where, right after its kind, like "Yrsa the Stout at (5209 1621 33)" - a position
# is x, z, then the height, the order the game's goto command takes
subjectPattern = re.compile(r'^(.+?) at \((-?[\d.]+) (-?[\d.]+) (-?[\d.]+)\)')

# A viking named by the lines that say who each viking is, like "New viking: Thorgrim at (5272 1648 31)"
namePattern = re.compile(r'^(?:New viking: |Death: |Snapshot of )(.+?) at \(')

# A position, like " at (5209 1621 33)"
positionPattern = re.compile(r' at \([^)]*\)')

# A snapshot's numbers
snapshotPattern = re.compile(r'^Snapshot: (\S+) fps on average, slowest frame (\d+)ms, (\d+) hitches - (\d+) ZDOs, (\d+) objects loaded, (\d+) items lying loaded, (\d+) vikings loaded')

# An exception counted again in a snapshot
repeatPattern = re.compile(r'^Snapshot: this exception came up (\d+) more times - (.*)$')

# A line of the totals, like "Totals - Eaten: 20 - Cooked Fish 10, Deer Stew 10"
totalPattern = re.compile(r'^Totals - (.+?): (-?[\d.]+)')

# A viking coming to the village, like "New viking: Thorgrim at (5272 1648 31), rolled up for the Swamp"
arrivalPattern = re.compile(r'^New viking: (.+?) at \(')

# A viking's death, like "Death: Thorgrim at (5298 1665 29) died - last hit by ZombieViking (EnemyHit, 33.7 damage)"
deathPattern = re.compile(r'^Death: (.+?) at \([^)]*\) died - (?:last hit by (.+?) \((\w+)|(no hit noted))')

# The job a line names, like "at its job: Loot," or "- job: Rest inside"
jobPattern = re.compile(r'job: ([A-Za-z]+)')

# A hitch, like "Hitch: a frame took 578ms", with the real time and the game's day and time it came at when its line was
# written later, like "Hitch: a frame took 1770ms at 23:52:52 day 2 11:32"
hitchPattern = re.compile(r'^Hitch: a frame took (\d+)ms(?: at (\d+):(\d+):(\d+) (?:day (\d+) (\d+:\d+)|unknown))?')

# A village's count of its resources at the start of a game day, like "Resources: the village at (5238 1639 31) on
# day 42 06:01, since day 41 06:00 - 135 items of 2 kinds, +15, +5 without players' moves - Stone 20, Wood 115 (+15);
# players put in Wood 10; queued in stations Barley 8; finished in stations BarleyFlour 3"
resourcesPattern = re.compile(r'^Resources: (.+?) on (day \d+ \d\d:\d\d), (?:the first count|since day \d+ \d\d:\d\d) - (\d+) items of \d+ kinds(?:, [+-]?\d+, [+-]?\d+ without players\' moves)? - (.*)$')

# An item in a count of resources, in what players moved or in what's still in the stations, like "Wood 115 (+15)" or
# "Wood 10"
resourceItemPattern = re.compile(r'^(\S+) (\d+)(?: \([+-]?\d+\))?$')

# What starts each part of a count of resources that lists how much of it is still in the stations - queued as what it
# is, finished but not dropped, or in older logs both together, as what it will be
inStationsPrefixes = ('queued in stations ', 'finished in stations ', 'still in stations ')

# How many items are named as falling or rising the most over a village's counts
resourceTrendsListed = 8

# A city viking's workday, like "Workday: Liv at (5209 1621 33), Watch (Night shift), took up Hunter for the day,
# day 42 06:00 to day 42 21:30, as it went to bed - 9 minutes at work, 3 of them with no work; at work: Hunt 6, Idle 3"
workdayPattern = re.compile(r'^Workday: (.+?) at \([^)]*\), (.+?), day (\d+) (\d\d:\d\d) to (?:day \d+ \d\d:\d\d|unknown), (.+?) - ([\d.]+) minutes at work, ([\d.]+) of them with no work(.*)$')

# A workday's profession, with the Watch's shift and the profession taken up for the day, like "Watch (Night shift),
# took up Hunter for the day"
workdayRolePattern = re.compile(r'^(.+?)(?: \((\w+) shift\))?(?:, took up (.+?) for the day)?$')

# How many of a profession's jobs and outputs are named over the run
workdayListed = 6

# The parts of a workday that aren't what it made or brought in - its time, the jobs it ended, and the food and potions
# the viking took from home for itself
workdayNotMade = ('at work', 'finished', 'stopped', 'other time', 'restocked')

# Whether a village kept itself fed over a game day, like "Food day: the village at (5238 1639 31) on day 42 - food
# made 30, bought 0, other in 2, used 28, other out 0, own net +2; raw made 10, bought 0, other in 0, used 14, other out
# 0, own net -4 - drawing down its raw food | meals gone without: 0 | food now: ..." - a run from an older build leaves
# out the meals gone without
foodDayPattern = re.compile(r'^Food day: (.+?) on day (\d+) - food made (\d+), bought (\d+), other in (\d+), used (\d+), other out (\d+), own net ([+-]?\d+); raw made (\d+), bought (\d+), other in (\d+), used (\d+), other out (\d+), own net ([+-]?\d+) - (.+?) \| (?:meals gone without: (\d+) \| )?food now: (.*)$')

# A village's coins over a game day, like "Gold day: Hvitstad at (5238 1639 31) on day 42 - in 1200, out 300, net
# +900 | coins now 1500, +900 since the last count, not noted 0"
goldDayPattern = re.compile(r'^Gold day: (.+?) on day (\d+) - in (\d+), out (\d+), net ([+-]?\d+) \| (.*)$')

# The coins a Gold day line says the village holds, like "coins now 1500, +900 since the last count, not noted 0" or
# "coins now 1500, the first count"
goldCountPattern = re.compile(r'^coins now (\d+)(?:, ([+-]?\d+) since the last count, not noted ([+-]?\d+))?')

# What a village's coins came in from and went out to over a game day, like "Gold flow on day 42 at Hvitstad at (5238,
# 31, 1639): in 1200 - sold to traders 800 (Ruby 600, Amber 200); out 300 - bought from traders 300 (Bread 300); net +900"
goldFlowPattern = re.compile(r'^Gold flow on day (\d+) at (.+?): (in .*)$')

# A village's progress toward its goals as a game day begins, like "Goals: Hvitstad at (5238 1639 31) on day 42 00:00 -
# wood 1796 of 3900; gear at full quality 12 of 310, by quality q1 280, q2 18, q3 12; upgraded 2; belts 66 of 66; coins
# to spend 18245; Vikings 62, away 4; goal ArmorLoxChest q2 for 26 hours, next Ready; waiting: BuyWiderPockets as ..."
goalsPattern = re.compile(r'^Goals: (.+?) on day (\d+) (\d\d:\d\d) - (.*)$')

# A part of that line counting something against how much of it is wanted, like "belts 66 of 66", or "wood 40" in a
# village that has no amount to keep
goalSharePattern = re.compile(r'^(.+?) (\d+)(?: of (\d+))?(?:, by quality (.*))?$')

# The part of that line naming what the village works toward
goalPattern = re.compile(r'^goal (.+) for (\d+) hours, next (.*)$')

# What Haldor sells the vikings, as that line names it, in the order the tables list it
goalPurchases = ('belts', 'circlets', 'wider pockets', 'deeper pockets')

# The vikings' AI in a snapshot's Perf lines, which starts the snapshot's block of them, like "Perf: the vikings' AI
# took 16.24ms a frame on average and 86.62ms at most, over 305 frames, 140.50ms a second" - a run from an older build
# leaves out the milliseconds a second
perfAIPattern = re.compile(r'^Perf: the vikings\' AI took ([\d.]+)ms a frame on average and ([\d.]+)ms at most, over (\d+) frames(?:, ([\d.]+)ms a second)?')

# The garbage collections and the managed heap in a snapshot's Perf lines, like "Perf: 13 garbage collections, one
# every 2.6s - the managed heap grew by 315MB in all, 9.32MB a second, and stands at 1377MB in use of 2472MB"
perfCollectionsPattern = re.compile(r'^Perf: (\d+) garbage collections?(?:, one every ([\d.]+)s)? - the managed heap grew by (\d+)MB in all, ([\d.]+)MB a second, and stands at (\d+)MB in use of (\d+)MB')

# A section's time in a snapshot's Perf lines, like "Perf: Job tick: RestJob - 29.30ms a second, 28112 calls, 0.04ms on
# average, 5.66ms at most, allocating 0.26MB a second"
perfSectionPattern = re.compile(r'^Perf: (?!allocated by )([A-Z][A-Za-z ]*?): (.+) - ([\d.]+)ms a second, (\d+) calls, ([\d.]+)ms on average, ([\d.]+)ms at most, allocating ([\d.]+)MB a second$')

# A section's allocations in a snapshot's Perf lines, like "Perf: allocated by Viking: walk - 0.32MB a second, 0.68KB a
# call on average"
perfAllocationPattern = re.compile(r'^Perf: allocated by ([A-Z][A-Za-z ]*?): (.+) - ([\d.]+)MB a second, ([\d.]+)KB a call on average$')

# The sections a snapshot's Perf lines leave out, like "Perf: 340 more sections, each 4.71ms a second or less"
perfLeftOutPattern = re.compile(r'^Perf: \d+ more sections, each ([\d.]+)ms a second or less$')

# The group of the steps of a frame, which don't nest and add up to the whole of it (see FrameLog in the mod)
frameGroup = 'Frame'

# A script's own update in a snapshot's Perf lines, or a part of one that's timed too, like "Perf: Scripts: VikingVillages
# VikingPoses.LateUpdate - 12.34ms a second, 28112 calls, 5.10us on average, 0.50ms at most" (see ScriptLog in the mod)
perfScriptPattern = re.compile(r'^Perf: (Scripts|Script part): (.+) - ([\d.]+)ms a second, (\d+) calls, ([\d.]+)us on average, ([\d.]+)ms at most$')

# The lines after the scripts in a snapshot's Perf lines, like "Perf: scripts' Update, ms a frame: the game 5.20,
# VikingVillages 3.10 - 1.35 left of the step's 9.65", what timing them cost, the vikings and creatures loaded and the
# Mod update sections in all
perfScriptTotalPattern = re.compile(r'^Perf: ((?:scripts\' |timing the scripts took |loaded on average: |the \d+ Mod update sections took ).+)$')

# How many scripts' updates are timed and what isn't, written as the run starts and once more are found, like "Perf:
# timing 312 updates of the game's and the mods' scripts, patched in 640.00ms, at 0.05us a call or more - not timed: ..."
perfTimedPattern = re.compile(r'^Perf: timing \d+ ')

# The groups of sections the mod times inside the game's own lists and updates (see PerfLog in the mod)
modGroups = ('Viking', 'Before the AI', 'Pick job', 'Begin job', 'Job tick', 'Find work', 'Mod update', 'Envoy')

# A single object's slow update, like "Slow: the AI update of Gunnlaug at (-4898 -1904 57) - job: Rest on bed, on the
# way took 11.1ms, ... - its slowest parts, which nest: Viking: village life 11.10ms, Pick job: RestJob 9.80ms"
slowUpdatePattern = re.compile(r'^Slow: the (AI update|fixed update) of (.+?) took ([\d.]+)ms(.*)$')

# A part named in a slow update's slowest parts, like "Find work: rolled: something to forage 8.85ms" or "Viking: walk
# 2.10ms (3 times)" - a part's name can hold commas, like "flames, poison, stings and roots"
slowPartPattern = re.compile(r'([A-Z][A-Za-z ]*?): (.+?) ([\d.]+)ms(?: \((\d+) times\))?(?:, |$)')

# The parts a slow update's line only counts, at its end, like "and 34 more, 1.92ms in all"
slowRestPattern = re.compile(r', and (\d+) more, ([\d.]+)ms in all$')

# A slow list of objects the game updates, like "Slow: MonoUpdaters.FixedUpdate.BaseAI took 52ms for 94 objects"
slowListPattern = re.compile(r'^Slow: (\S+) took (\d+)ms for (\d+) objects(.*)$')

# A garbage collection noted in a slow line or a hitch, like "(a garbage collection in that time)"
collectionNotePattern = re.compile(r'\((a|\d+) garbage collections? in that time\)')

# How many slow updates a slow line stands for, like "the slowest of 5 slow updates since the last line"
slowestOfPattern = re.compile(r'the slowest of (\d+) slow')

# A hitch, like "Hitch: a frame took 284ms, with 3 more since the last line - 124 vikings and 57257 objects loaded, 1ms
# of it updating the pieces' wear and support and 86ms the vikings' AI - the managed heap at 1209MB in use of 1406MB" from
# an older build, or with "at 23:52:52 day 2 11:32, the slowest of 2 hitches since the last line" after its milliseconds
hitchDetailPattern = re.compile(r'^Hitch: a frame took (\d+)ms(?: at [\d:]+ (?:day \d+ [\d:]+|unknown))?(?:, with (\d+) more since the last line|, the slowest of (\d+) hitches since the last line)? - (\d+) vikings and (\d+) objects loaded, (\d+)ms of it updating the pieces\' wear and support and (\d+)ms the vikings\' AI(?: \((a|\d+) garbage collections? in that time\))? - the managed heap at (\d+)MB in use of (\d+)MB')

# How many of each are listed in the performance section - the costliest sections, those climbing through the run,
# those allocating the most, the parts named by slow updates, the slowest updates and the longest hitches
perfSectionsListed = 25
perfClimbingListed = 10
perfAllocatingListed = 15
slowPartsListed = 15
slowestListed = 8
hitchesListed = 20

# Parenthesized words right after a line's subject, like "(Loot)"
leadingAsidePattern = re.compile(r'^\s*(\([^)]*\)\s*)+')

# How many points through the run the totals and the village are shown at
samplesShown = 6

# The levels, most serious first
levelOrder = {'Fatal': 0, 'Error': 1, 'Warning': 2, 'Message': 3, 'Info': 4, 'Debug': 5}

# Kinds whose subjects and places aren't listed - they're summaries, or about the whole village
unplacedKinds = ('Totals', 'Snapshot', 'Snapshot of a village', 'Snapshot of a viking', 'Snapshot of an exception', 'Snapshot of travel', 'Snapshot of neighbor news', 'Exception', 'Hitch', 'Watch', 'Resources', 'Workday', 'Food day', 'Gold day', 'Goals', 'Perf', 'Slow')

# How big a place is when lines are grouped by where they happened, in meters
placeSize = 4

# The fewest lines of a kind for its subjects and places to be listed, and how many of each are listed
subjectsFrom = 5
subjectsListed = 5

# How many of the longest quiet stretches are listed, and the shortest that's listed, in seconds
gapsListed = 8
gapShortest = 120

# How much of a line is shown as an example, in characters
exampleLength = 150


class Entry:
	"""
	A line the plugin wrote while the run was going, with the lines that follow it without a time of their own, like a
	stuck viking's trace or an exception's stack
	"""

	def __init__(self, lineNumber, level, elapsed, day, clock, text):
		"""
		Makes an entry

		@param lineNumber Its line in the file, from 1
		@param level Its log level, like Warning
		@param elapsed Seconds since midnight on the day the run started
		@param day The game's day, or None for a line written outside a world
		@param clock The game's time of day, like 08:31, or None for a line written outside a world
		@param text The line after its level and time
		"""
		self.lineNumber = lineNumber
		self.level = level
		self.elapsed = elapsed
		self.day = day
		self.clock = clock
		self.text = text
		self.kind = ''
		self.more = []

	def gameTime(self):
		"""
		Writes the game time the entry was written at

		@return Like "day 37 12:55", or "outside a world" for a line stamped "unknown", like the ones written as the game
			closes
		"""
		return(('day ' + str(self.day) + ' ' + self.clock) if self.day is not None else 'outside a world')

	def when(self):
		"""
		Writes when the entry was written, for the overview

		@return Like "line 530 (07:25:27, day 37 12:55)"
		"""
		return('line ' + str(self.lineNumber) + ' (' + realClock(self.elapsed) + ', ' + self.gameTime() + ')')


def kindOf(text, names):
	"""
	Works out what kind of line a line is - the words before its first colon, like Stuck or Given up, with snapshots and
	totals told apart by what they're of, and when it has no kind before a colon, its first words without positions or
	numbers, and with each viking's name as <viking> so the lines about different vikings are one kind

	@param text The line, after its level and time
	@param names A pattern matching every viking's name, or None when there are none
	@return The kind
	"""
	if text.startswith('Totals'):
		return('Totals')
	if text.startswith('Snapshot of the village'):
		return('Snapshot of a village')
	if text.startswith('Snapshot of travel') or text.startswith('Snapshot of neighbor news'):
		return(text.split(':')[0])
	if text.startswith('Snapshot of '):
		return('Snapshot of a viking')
	if text.startswith('Snapshot: this exception'):
		return('Snapshot of an exception')
	if text.startswith('Watch of the village'):
		return('Watch')
	if text.startswith('Exception'):
		return('Exception')
	match = kindPattern.match(text)
	if match is not None:
		return(match.group(1))
	plain = positionPattern.sub('', text)
	if names is not None:
		plain = names.sub('<viking>', plain)
	words = re.sub(r'\(.*?\)|\d+', '', plain).split()
	return(' '.join(words[:3]))


def assignKinds(entries):
	"""
	Works out each entry's kind (see kindOf), once every viking's name is known from the whole run

	@param entries The entries
	"""
	found = set()
	for entry in entries:
		match = namePattern.match(entry.text)
		if match is not None and not match.group(1).startswith('the village'):
			found.add(match.group(1))
	# The longest first, so a name that starts another doesn't take its place
	names = (re.compile('|'.join(re.escape(name) for name in sorted(found, key=len, reverse=True))) if found else None)
	for entry in entries:
		entry.kind = kindOf(entry.text, names)


def spread(items, count):
	"""
	Picks items spread evenly through a list, its first and last among them

	@param items The list
	@param count How many to pick at most
	@return The items picked, in order
	"""
	if len(items) <= count:
		return(list(items))
	return([items[round(index * (len(items) - 1) / (count - 1))] for index in range(count)])


def counted(counter, listed):
	"""
	Writes the most common things a counter counted, with their counts

	@param counter The counter
	@param listed How many to write at most
	@return Like "Thorgrim 12, Liv 3"
	"""
	return(', '.join(thing + ' ' + str(count) for thing, count in counter.most_common(listed)))


def realClock(elapsed):
	"""
	Writes a time of day from seconds since midnight on the day the run started

	@param elapsed The seconds
	@return Like "07:25:27", with "+1d " in front on the next day
	"""
	days, seconds = divmod(int(elapsed), 86400)
	text = '%02d:%02d:%02d' % (seconds // 3600, (seconds // 60) % 60, seconds % 60)
	return((('+' + str(days) + 'd ') if days > 0 else '') + text)


def findLog(name, valheimPath):
	"""
	Finds the run's file to look at

	@param name A path, the name of a file in the test log folder with or without .log, or '' for the newest there
	@param valheimPath The Valheim install folder
	@return The file's path, made absolute when given as a path, so its folder is known for the other runs in it
	"""
	folder = os.path.join(valheimPath, 'BepInEx', 'VikingVillagesTestLog')
	if name and os.path.isfile(name):
		return(os.path.abspath(name))
	if name:
		path = os.path.join(folder, (name if name.lower().endswith('.log') else name + '.log'))
		if not os.path.isfile(path):
			raise SystemExit('Found no run called ' + name + ' in ' + folder)
		return(path)
	if not os.path.isdir(folder):
		raise SystemExit('Found no test log folder at ' + folder)
	logs = [os.path.join(folder, file) for file in os.listdir(folder) if file.lower().endswith('.log')]
	if not logs:
		raise SystemExit('Found no runs in ' + folder)
	return(max(logs, key=os.path.getmtime))


def readRun(path):
	"""
	Reads a run's file into its header, its entries and the line saying how it ended

	@param path The file
	@return The header's lines, the entries, and the Ended line or None when the file has none
	"""
	header = []
	entries = []
	ended = None
	dayOffset = 0
	last = 0
	with open(path, encoding='utf-8', errors='replace') as file:
		for lineNumber, line in enumerate(file, 1):
			line = line.rstrip('\n')
			match = entryPattern.match(line)
			if match is None:
				if line.startswith('Ended: '):
					ended = line
				elif entries:
					entries[-1].more.append(line)
				elif line.strip():
					header.append(line)
				continue
			level, hours, minutes, seconds, day, clock, text = match.groups()
			elapsed = int(hours) * 3600 + int(minutes) * 60 + int(seconds) + dayOffset
			# The time of day starts over at midnight
			if elapsed < last - 3600:
				dayOffset += 86400
				elapsed += 86400
			last = elapsed
			entries.append(Entry(lineNumber, level, elapsed, (int(day) if day is not None else None), clock, text))
	assignKinds(entries)
	return(header, entries, ended)


def describeOther(path):
	"""
	Describes another run in the folder by its file's name, its biome and when it was last written

	@param path The file
	@return The description, like "testlog-1.log (Plains, 2026-12-26)", without the biome when its first line names none
	"""
	with open(path, encoding='utf-8', errors='replace') as file:
		biome = file.readline().strip().rpartition(', in the ')
	written = datetime.datetime.fromtimestamp(os.path.getmtime(path)).strftime('%Y-%m-%d')
	return(os.path.basename(path) + ' (' + ((biome[2] + ', ') if biome[1] else '') + written + ')')


def printRun(path, header, entries, ended):
	"""
	Prints how the run went - its file, header, how long it ran and how it ended

	@param path The file
	@param header The header's lines
	@param entries The entries
	@param ended The Ended line, or None
	"""
	print('# Run')
	print(path + ' - ' + str(os.path.getsize(path) // 1024) + ' KB, last written ' + datetime.datetime.fromtimestamp(os.path.getmtime(path)).strftime('%Y-%m-%d %H:%M'))
	for line in header:
		print(line)
	print(ended if ended is not None else 'No Ended line - the game may have crashed or closed without ending the run, or it is still going')
	if entries:
		first = entries[0]
		lastEntry = entries[-1]
		days = [entry.day for entry in entries if entry.day is not None]
		print('Entries from ' + first.when() + ' to ' + lastEntry.when() + ' - ' + str(round((lastEntry.elapsed - first.elapsed) / 60)) + ' minutes, ' + (('game days ' + str(days[0]) + ' to ' + str(days[-1])) if days else 'no game days') + ', ' + str(len(entries)) + ' entries')
	for entry in entries:
		if entry.text.startswith('Test run'):
			print(entry.when() + ': ' + entry.text)
	folder = os.path.dirname(path)
	own = os.path.normcase(os.path.abspath(path))
	others = sorted(file for file in os.listdir(folder) if file.lower().endswith('.log') and os.path.normcase(os.path.abspath(os.path.join(folder, file))) != own)
	if others:
		print('Other runs in the folder: ' + ', '.join(describeOther(os.path.join(folder, file)) for file in others))
	print()


def printBuild(valheimPath, header):
	"""
	Prints when the installed mod was built, and the commits to it since, which the run may not have had

	@param valheimPath The Valheim install folder
	@param header The run's header lines, for when it started
	"""
	print('# Build')
	plugins = os.path.join(valheimPath, 'BepInEx', 'plugins')
	found = []
	for folder, _, files in os.walk(plugins):
		for file in files:
			if file.lower() == 'vikingvillages.dll':
				found.append(os.path.join(folder, file))
	if not found:
		print('Found no VikingVillages.dll in ' + plugins)
		print()
		return
	built = datetime.datetime.fromtimestamp(max(os.path.getmtime(path) for path in found))
	for path in found:
		print(path + ' - written ' + datetime.datetime.fromtimestamp(os.path.getmtime(path)).strftime('%Y-%m-%d %H:%M:%S'))
	for line in header:
		match = startedPattern.match(line)
		if match is not None and built > datetime.datetime.strptime(match.group(1), '%Y-%m-%d %H:%M:%S'):
			print('It was written after the run started, so the run had an earlier build - the commits below are from later than the run\'s')
	result = subprocess.run(['git', 'log', '--since=' + built.strftime('%Y-%m-%d %H:%M:%S'), '--format=%h %ci %s', '--'] + list(modFolders), cwd=repoFolder, capture_output=True, text=True, encoding='utf-8')
	commits = result.stdout.strip()
	print('Commits to the mod since, which the run may not have had - one a few minutes after may well have been in it, as the user often builds before committing:')
	print(commits if commits else ('None' if result.returncode == 0 else 'Couldn\'t read them: ' + result.stderr.strip()))
	print()


def printKinds(entries):
	"""
	Prints how many of each kind of line the run wrote, at each level, with where the first and last are and the first
	as an example - the most serious levels first, then the most common kinds

	@param entries The entries
	"""
	groups = collections.OrderedDict()
	for entry in entries:
		groups.setdefault((entry.level, entry.kind), []).append(entry)
	print('# Kinds of line')
	print('count | level | kind | first | last | first example')
	for (level, kind), group in sorted(groups.items(), key=lambda item: (levelOrder.get(item[0][0], 9), -len(item[1]))):
		example = group[0].text[:exampleLength]
		print(str(len(group)) + ' | ' + level + ' | ' + kind + ' | ' + group[0].when() + ' | ' + group[-1].when() + ' | ' + example)
	print()


def printExceptions(entries):
	"""
	Prints each kind of exception where it was first written, with the start of its stack, and how many more times each
	came up in all

	@param entries The entries
	"""
	print('# Exceptions')
	found = False
	for entry in entries:
		if entry.kind == 'Exception':
			found = True
			print(entry.when() + ': ' + entry.text[:300])
			for line in entry.more[:4]:
				print('    ' + line[:200])
	repeats = collections.Counter()
	for entry in entries:
		match = repeatPattern.match(entry.text)
		if match is not None:
			repeats[match.group(2)[:200]] += int(match.group(1))
	for key, count in repeats.most_common():
		print(str(count) + ' more times in all: ' + key)
	if not found:
		print('None')
	print()


def printSubjects(entries):
	"""
	Prints, for each common kind of line named before its colon, who or what it was most about, the places it happened
	most, in squares placeSize across, the two together, what the line says they were doing, the jobs it names, and what
	follows its first dash, which is often why - so one viking, item, spot or reason that comes up over and over stands
	out

	@param entries The entries
	"""
	groups = collections.OrderedDict()
	for entry in entries:
		if entry.kind in unplacedKinds or not entry.text.startswith(entry.kind + ':'):
			continue
		rest = entry.text[len(entry.kind) + 1:].strip()
		match = subjectPattern.match(rest)
		if match is None:
			continue
		groups.setdefault((entry.level, entry.kind), []).append((match, rest[match.end():]))
	print('# Who and where, for kinds with ' + str(subjectsFrom) + ' or more lines')
	for (level, kind), found in sorted(groups.items(), key=lambda item: (levelOrder.get(item[0][0], 9), -len(item[1]))):
		if len(found) < subjectsFrom:
			continue
		subjects = collections.Counter()
		places = collections.Counter()
		pairs = collections.Counter()
		doings = collections.Counter()
		jobs = collections.Counter()
		reasons = collections.Counter()
		for match, after in found:
			place = '(' + str(round(float(match.group(2)) / placeSize) * placeSize) + ' ' + str(round(float(match.group(3)) / placeSize) * placeSize) + ')'
			subjects[match.group(1)] += 1
			places[place] += 1
			pairs[match.group(1) + ' at ' + place] += 1
			plain = re.sub(r'\d[\d.]*', '', positionPattern.sub('', leadingAsidePattern.sub('', after)))
			doings[' '.join(plain.split()[:3])] += 1
			job = jobPattern.search(after)
			if job is not None:
				jobs[job.group(1)] += 1
			if ' - ' in plain:
				reasons[' '.join(plain.split(' - ', 1)[1].split()[:5])] += 1
		print(kind + ' (' + level + ', ' + str(len(found)) + ')')
		print('    who: ' + counted(subjects, subjectsListed))
		print('    where: ' + counted(places, subjectsListed))
		print('    who where: ' + counted(pairs, subjectsListed))
		for label, counter in (('doing', doings), ('jobs', jobs), ('after the dash', reasons)):
			if len(counter) > 1:
				print('    ' + label + ': ' + counted(counter, subjectsListed))
	print()


def printVikings(entries):
	"""
	Prints each viking's lives through the run - when they came, when they died and of what, and how long they lived, in
	real minutes - so vikings dying soon after they come, or one after another, stand out

	@param entries The entries
	"""
	lives = collections.OrderedDict()
	for entry in entries:
		match = arrivalPattern.match(entry.text)
		if match is not None:
			lives.setdefault(match.group(1), []).append([entry, None, ''])
			continue
		match = deathPattern.match(entry.text)
		if match is not None:
			cause = ((match.group(2) + ' (' + match.group(3) + ')') if match.group(2) is not None else match.group(4))
			runs = lives.setdefault(match.group(1), [])
			if not runs or runs[-1][1] is not None:
				runs.append([None, entry, cause])
			else:
				runs[-1][1] = entry
				runs[-1][2] = cause
			continue
		if entry.kind == 'Snapshot of a viking':
			match = namePattern.match(entry.text)
			if match is not None and match.group(1) not in lives:
				lives[match.group(1)] = [[None, None, '']]
	deaths = sum(1 for runs in lives.values() for run in runs if run[1] is not None)
	print('# Vikings - ' + str(len(lives)) + ' seen, ' + str(deaths) + ' deaths')
	print('name | came | died | lived | last hit by')
	for name, runs in lives.items():
		for arrived, died, cause in runs:
			came = (arrived.when() if arrived is not None else 'there before the run, or not seen coming')
			lived = ''
			if arrived is not None and died is not None:
				lived = str(round((died.elapsed - arrived.elapsed) / 60, 1)) + ' min'
			print(name + ' | ' + came + ' | ' + (died.when() if died is not None else 'alive at the end') + ' | ' + lived + ' | ' + cause)
	print()


def printSnapshots(entries):
	"""
	Prints the numbers of each snapshot of how the game ran, one row each, so a slide or a climb over the run shows

	@param entries The entries
	"""
	print('# Snapshots')
	print('line | real time | game time | fps | slowest ms | hitches | ZDOs | objects loaded | items lying | vikings loaded')
	for entry in entries:
		match = snapshotPattern.match(entry.text)
		if match is not None:
			print(str(entry.lineNumber) + ' | ' + realClock(entry.elapsed) + ' | ' + entry.gameTime() + ' | ' + ' | '.join(match.groups()))
	hitches = []
	for entry in entries:
		match = hitchPattern.match(entry.text)
		if match is not None:
			hitches.append(hitchTime(entry).gameTime() + ' ' + match.group(1) + 'ms')
	print('Hitches written, at game times: ' + (', '.join(hitches) if hitches else 'none'))
	print()


def readPerfBlocks(entries):
	"""
	Reads the Perf lines each snapshot writes (see PerfLog.Report in the mod) into a block per snapshot, leaving out a
	block over no frames, like the one written as the run starts

	@param entries The entries
	@return The blocks in order, each a dict of the entry its block starts at, the real seconds it covers, the snapshot's
		numbers (a match of snapshotPattern, or None), the vikings' AI's average and longest milliseconds a frame, its
		frames and its milliseconds a second (None from an older build), its garbage collections (a match of
		perfCollectionsPattern, or None), its sections by group and name, each milliseconds a second, calls,
		average and longest milliseconds a call and megabytes allocated a second, the most milliseconds a second a
		section left out of them took (0 when none was), the steps of its frames by name (none from an older build),
		with the same numbers as the sections, its scripts' own updates by group and name, each milliseconds a second,
		calls, average microseconds and longest milliseconds a call, the lines adding them up (none of either from an
		older build), and its allocations by group and name, each megabytes a second and kilobytes a call
	"""
	blocks = []
	snapshot = None
	previous = (entries[0].elapsed if entries else 0)
	for entry in entries:
		match = snapshotPattern.match(entry.text)
		if match is not None:
			snapshot = match
			continue
		match = perfAIPattern.match(entry.text)
		if match is not None:
			blocks.append({
				'entry': entry,
				'period': entry.elapsed - previous,
				'snapshot': snapshot,
				'aiAverage': float(match.group(1)),
				'aiMost': float(match.group(2)),
				'frames': int(match.group(3)),
				'aiPerSecond': (float(match.group(4)) if match.group(4) is not None else None),
				'collections': None,
				'sections': {},
				'leftOut': 0.0,
				'steps': {},
				'scripts': {},
				'scriptTotals': [],
				'allocations': {}
			})
			previous = entry.elapsed
			snapshot = None
			continue
		if not blocks or not entry.text.startswith('Perf: '):
			continue
		block = blocks[-1]
		match = perfCollectionsPattern.match(entry.text)
		if match is not None:
			block['collections'] = match
			continue
		match = perfSectionPattern.match(entry.text)
		if match is not None:
			group, name, perSecond, calls, average, most, megabytes = match.groups()
			numbers = (float(perSecond), int(calls), float(average), float(most), float(megabytes))
			if group == frameGroup:
				block['steps'][name] = numbers
			else:
				block['sections'][(group, name)] = numbers
			continue
		match = perfLeftOutPattern.match(entry.text)
		if match is not None:
			# The frame's steps, written after the sections, end with a line like it for the steps left out
			if not block['steps']:
				block['leftOut'] = float(match.group(1))
			continue
		match = perfScriptPattern.match(entry.text)
		if match is not None:
			block['scripts'][(match.group(1), match.group(2))] = (float(match.group(3)), int(match.group(4)), float(match.group(5)), float(match.group(6)))
			continue
		match = perfScriptTotalPattern.match(entry.text)
		if match is not None:
			block['scriptTotals'].append(match.group(1))
			continue
		match = perfAllocationPattern.match(entry.text)
		if match is not None:
			block['allocations'][(match.group(1), match.group(2))] = (float(match.group(3)), float(match.group(4)))
	return([block for block in blocks if block['frames'] > 0])


def sectionName(key):
	"""
	Writes a section's name with its group, marking the sections the mod times inside the game's lists

	@param key The section's group and name
	@return Like "Job tick: RestJob" or "Game list: MonoUpdaters.FixedUpdate.BaseAI (game)"
	"""
	return(key[0] + ': ' + key[1] + ('' if key[0] in modGroups else ' (game)'))


def printPerfSnapshots(blocks):
	"""
	Prints each snapshot's frame rate, hitches, what was loaded, the vikings' AI's milliseconds a frame and a second, the
	garbage collections and the managed heap, a row each, so a slide or a climb through the run shows

	@param blocks The blocks of Perf lines (see readPerfBlocks)
	"""
	print('## By snapshot')
	print('The vikings\' AI updates at a fixed rate, so its ms a second is the work it does, and its ms a frame climbs with the same work as the frame rate falls')
	print('line | real time | game time | fps | slowest ms | hitches | vikings loaded | objects loaded | vikings\' AI ms a frame, average | at most | ms a second | garbage collections | one every | heap grew MB a second | heap MB in use of size')
	for block in blocks:
		entry = block['entry']
		snapshot = block['snapshot']
		collected = block['collections']
		cells = [str(entry.lineNumber), realClock(entry.elapsed), entry.gameTime()]
		cells += ([snapshot.group(1), snapshot.group(2), snapshot.group(3), snapshot.group(7), snapshot.group(5)] if snapshot is not None else ['-'] * 5)
		cells += [amountText(block['aiAverage']), amountText(block['aiMost']), (amountText(block['aiPerSecond']) if block['aiPerSecond'] is not None else '-')]
		cells += ([collected.group(1), ((collected.group(2) + 's') if collected.group(2) else '-'), collected.group(4), collected.group(5) + ' of ' + collected.group(6)] if collected is not None else ['-'] * 4)
		print(' | '.join(cells))
	print()


def printPerfSections(blocks):
	"""
	Prints the sections that cost the most through the run, by their milliseconds a second averaged over every snapshot
	- with their milliseconds a second at points through the run, how many calls a second, how long a call took on
	average and at most, and what they allocated - so where the time goes, and a section doing its work too often or
	taking too long at a time, shows

	@param blocks The blocks of Perf lines (see readPerfBlocks)
	"""
	keys = set(key for block in blocks for key in block['sections'])
	ranked = sorted(keys, key=lambda key: -sum(block['sections'].get(key, (0.0,))[0] for block in blocks))
	picked = spread(list(range(len(blocks))), samplesShown)
	print('## Costliest sections, ms a second averaged over all ' + str(len(blocks)) + ' snapshots')
	print('Each snapshot lists only its 30 costliest and every "Before the AI" part, so a "-" was below them. Sections nest - a job\'s tick inside the viking\'s village life, inside its AI update, inside the game\'s list - so their times overlap, and the innermost name the cause. (game) marks the game\'s own lists and updates, which hold the vikings\' updates too')
	print('section | listed in | ms a second at ' + ', '.join(blocks[index]['entry'].gameTime() for index in picked) + ' | average ms a second | calls a second | ms a call | worst ms | MB a second')
	for key in ranked[:perfSectionsListed]:
		listed = [block for block in blocks if key in block['sections']]
		calls = sum(block['sections'][key][1] for block in listed)
		seconds = sum(block['period'] for block in listed)
		perCall = ((sum(block['sections'][key][1] * block['sections'][key][2] for block in listed) / calls) if calls > 0 else 0.0)
		cells = [sectionName(key), str(len(listed))]
		cells.append(', '.join((amountText(blocks[index]['sections'][key][0]) if key in blocks[index]['sections'] else '-') for index in picked))
		cells.append(amountText(sum(block['sections'][key][0] for block in listed) / len(blocks)))
		cells.append(amountText(calls / seconds) if seconds > 0 else '-')
		cells.append(str(round(perCall, 3)))
		cells.append(amountText(max(block['sections'][key][3] for block in listed)))
		cells.append(str(round(sum(block['sections'][key][4] for block in listed) / len(listed), 2)))
		print(' | '.join(cells))
	print()


def printPerfClimbing(blocks):
	"""
	Prints the sections whose cost climbed the most from the first third of the run to the last - their milliseconds a
	second, milliseconds a call and calls a second in each - so something growing without end, like a list never
	pruned, shows apart from more vikings or more work

	@param blocks The blocks of Perf lines (see readPerfBlocks)
	"""
	print('## Sections climbing, from the first third of the run to the last')
	print('A snapshot that leaves a section out counts as the most a section it left out took, so a "<" marks a cost that may be lower')
	third = len(blocks) // 3
	if third < 2:
		print('Too few snapshots')
		print()
		return
	first = blocks[:third]
	last = blocks[-third:]

	def measure(part, key):
		"""
		Works out a section's cost over some of the snapshots

		@param part The snapshots' blocks
		@param key The section's group and name
		@return Its milliseconds a second averaged over them, taking the most a section left out took where it wasn't
			listed, its milliseconds a call and its calls a second where it was, or None for those when it never was,
			and whether the first is exact, with nothing left out
		"""
		listed = [block for block in part if key in block['sections']]
		# The parts before the AI are always listed, so one that isn't didn't run
		leftOut = [(0.0 if key[0] == 'Before the AI' else block['leftOut']) for block in part if key not in block['sections']]
		perSecond = (sum(block['sections'][key][0] for block in listed) + sum(leftOut)) / len(part)
		calls = sum(block['sections'][key][1] for block in listed)
		seconds = sum(block['period'] for block in listed)
		perCall = ((sum(block['sections'][key][1] * block['sections'][key][2] for block in listed) / calls) if calls > 0 else None)
		return(perSecond, perCall, ((calls / seconds) if seconds > 0 else None), sum(leftOut) == 0)

	def vikings(part):
		"""
		Averages the vikings loaded and the vikings' AI's milliseconds a frame and a second over some of the snapshots

		@param part The snapshots' blocks
		@return The words, like "61 vikings, 9.5ms a frame, 140ms a second"
		"""
		loaded = [int(block['snapshot'].group(7)) for block in part if block['snapshot'] is not None]
		perSecond = [block['aiPerSecond'] for block in part if block['aiPerSecond'] is not None]
		return((amountText(sum(loaded) / len(loaded)) if loaded else '?') + ' vikings, ' + amountText(sum(block['aiAverage'] for block in part) / len(part)) + 'ms a frame' + ((', ' + amountText(sum(perSecond) / len(perSecond)) + 'ms a second') if perSecond else ''))

	print('Vikings loaded and their AI, on average: ' + vikings(first) + ' -> ' + vikings(last))
	climbing = []
	for key in set(key for block in blocks for key in block['sections']):
		before = measure(first, key)
		after = measure(last, key)
		if after[1] is not None and after[0] >= 1.0 and after[0] >= 1.5 * before[0]:
			climbing.append((after[0] - before[0], key, before, after))
	if not climbing:
		print('None climbed by half or more')
	else:
		print('section | ms a second | ms a call | calls a second')

	def text(number, digits):
		"""
		Writes a measure, or "-" when there's none

		@param number The measure, or None
		@param digits The decimal places
		@return The words
		"""
		return('-' if number is None else str(round(number, digits)))

	for _, key, before, after in sorted(climbing, key=lambda item: -item[0])[:perfClimbingListed]:
		print(sectionName(key) + ' | ' + ('' if before[3] else '<') + text(before[0], 2) + ' -> ' + ('' if after[3] else '<') + text(after[0], 2) + ' | ' + text(before[1], 3) + ' -> ' + text(after[1], 3) + ' | ' + text(before[2], 1) + ' -> ' + text(after[2], 1))
	print()


def printFrameSteps(blocks):
	"""
	Prints where each frame went, by the steps of Unity's player loop - the milliseconds a frame of each at points through
	the run, the costliest first - so what grows as the frame rate falls shows. Prints nothing for a run from a build that
	doesn't time them

	@param blocks The blocks of Perf lines (see readPerfBlocks)
	"""
	timed = [block for block in blocks if block['steps'] and block['period'] > 0 and block['frames'] > 0]
	if not timed:
		return

	def perFrame(block, name):
		"""
		Works out how long a step took a frame

		@param block The snapshot's block
		@param name The step's name
		@return The milliseconds a frame, or 0 when it wasn't listed
		"""
		return(block['steps'].get(name, (0.0,))[0] * block['period'] / block['frames'])

	picked = spread(timed, samplesShown)
	print('## Where each frame goes, ms a frame')
	print('The steps don\'t overlap, and together they are the whole frame. Each snapshot lists only its 15 costliest, so a "-" was below them. The scripts\' steps (ScriptRunBehaviour...) hold the sections above, and a FixedUpdate step runs several times a frame when the frame rate is below 50')
	print('step | at ' + ', '.join(block['entry'].gameTime() for block in picked) + ' | times a frame, first -> last | worst ms | MB a second')
	print('whole frame | ' + ', '.join(amountText(1000.0 * block['period'] / block['frames']) for block in picked) + ' | - | - | -')
	for name in sorted(set(name for block in timed for name in block['steps']), key=lambda name: -sum(perFrame(block, name) for block in timed)):
		listed = [block for block in timed if name in block['steps']]
		cells = [name]
		cells.append(', '.join((amountText(perFrame(block, name)) if name in block['steps'] else '-') for block in picked))
		cells.append(' -> '.join(str(round(block['steps'][name][1] / block['frames'], 2)) for block in (listed[0], listed[-1])))
		cells.append(amountText(max(block['steps'][name][3] for block in listed)))
		cells.append(str(round(sum(block['steps'][name][4] for block in listed) / len(listed), 2)))
		print(' | '.join(cells))
	print()


def printScripts(blocks):
	"""
	Prints the costliest of the scripts' own updates, the game's and every mod's, by their milliseconds a frame at points
	through the run, and the lines adding them up at its start and end - so whose scripts grow as the frame rate falls
	shows. Prints nothing for a run from a build that doesn't time them

	@param blocks The blocks of Perf lines (see readPerfBlocks)
	"""
	timed = [block for block in blocks if block['scripts'] and block['period'] > 0]
	if not timed:
		return

	def perFrame(block, key):
		"""
		Works out how long a script's update took a frame

		@param block The snapshot's block
		@param key The script's group and name
		@return The milliseconds a frame, or 0 when it wasn't listed
		"""
		return(block['scripts'].get(key, (0.0,))[0] * block['period'] / block['frames'])

	picked = spread(timed, samplesShown)
	print('## Scripts\' own updates, ms a frame')
	print('Each is the mod\'s name, then the class and its Update, LateUpdate or FixedUpdate. The scripts don\'t overlap and are inside the frame\'s ScriptRunBehaviour steps, and a script part is inside one of them or a game list. Each snapshot lists only its 30 costliest, so a "-" was below them. What the game\'s update lists run, the vikings\' AI too, is in the game\'s MonoUpdaters')
	print('script | at ' + ', '.join(block['entry'].gameTime() for block in picked) + ' | calls a frame, first -> last | us a call, first -> last | worst ms')
	for key in sorted(set(key for block in timed for key in block['scripts']), key=lambda key: -sum(perFrame(block, key) for block in timed))[:perfSectionsListed]:
		listed = [block for block in timed if key in block['scripts']]
		cells = [('part: ' if key[0] == 'Script part' else '') + key[1]]
		cells.append(', '.join((str(round(perFrame(block, key), 2)) if key in block['scripts'] else '-') for block in picked))
		cells.append(' -> '.join(str(round(block['scripts'][key][1] / block['frames'], 1)) for block in (listed[0], listed[-1])))
		cells.append(' -> '.join(str(block['scripts'][key][2]) for block in (listed[0], listed[-1])))
		cells.append(amountText(max(block['scripts'][key][3] for block in listed)))
		print(' | '.join(cells))
	for block in (timed[0], timed[-1]):
		print('At ' + block['entry'].gameTime() + ':')
		for line in block['scriptTotals']:
			print('    ' + line)
	print()


def printPerfAllocations(blocks):
	"""
	Prints the sections that allocated the most on the managed heap, averaged over every snapshot, with the most in one
	and how much a call - what makes the garbage collections

	@param blocks The blocks of Perf lines (see readPerfBlocks)
	"""
	print('## Allocating most, MB a second averaged over all ' + str(len(blocks)) + ' snapshots')
	amounts = collections.defaultdict(list)
	perCall = collections.defaultdict(list)
	for block in blocks:
		for key, (megabytes, kilobytes) in block['allocations'].items():
			amounts[key].append(megabytes)
			perCall[key].append(kilobytes)
		for key, section in block['sections'].items():
			if key not in block['allocations'] and section[4] > 0:
				amounts[key].append(section[4])
	print('section | average MB a second | most MB a second | KB a call on average')
	for key in sorted(amounts, key=lambda key: -sum(amounts[key]))[:perfAllocatingListed]:
		print(sectionName(key) + ' | ' + str(round(sum(amounts[key]) / len(blocks), 2)) + ' | ' + str(round(max(amounts[key]), 2)) + ' | ' + ((str(round(sum(perCall[key]) / len(perCall[key]), 2))) if perCall[key] else '-'))
	print()


def collectionCount(text):
	"""
	Reads how many garbage collections a slow line or a hitch notes

	@param text The line
	@return The count, 0 when it notes none
	"""
	match = collectionNotePattern.search(text)
	if match is None:
		return(0)
	return(1 if match.group(1) == 'a' else int(match.group(1)))


def printSlowUpdates(entries):
	"""
	Prints the single updates and the game's lists written as slow (see TestLogSlow in the mod) - the jobs and vikings
	the slow updates were of, the parts they name and how slow those were, and the slowest of them - so a job or finder
	that keeps taking too long in one frame shows

	@param entries The entries
	"""
	updates = []
	lists = collections.OrderedDict()
	for entry in entries:
		match = slowUpdatePattern.match(entry.text)
		if match is not None:
			updates.append((entry, match))
			continue
		match = slowListPattern.match(entry.text)
		if match is not None:
			lists.setdefault(match.group(1), []).append((entry, match))
	print('## Slow single updates')
	if not updates:
		print('None')
	else:
		standing = sum((int(found.group(1)) if found is not None else 1) for found in (slowestOfPattern.search(match.group(4)) for _, match in updates))
		jobs = collections.Counter()
		vikings = collections.Counter()
		partLines = collections.Counter()
		partWorst = {}
		partTotals = collections.Counter()
		rests = []
		withCollections = 0
		for entry, match in updates:
			described = match.group(2)
			job = jobPattern.search(described)
			subject = subjectPattern.match(described)
			jobs[(job.group(1) if job is not None else positionPattern.sub('', described))] += 1
			if subject is not None and job is not None:
				vikings[subject.group(1)] += 1
			withCollections += (1 if collectionCount(match.group(4)) > 0 else 0)
			if 'which nest: ' in match.group(4):
				named = match.group(4).split('which nest: ', 1)[1]
				rest = slowRestPattern.search(named)
				if rest is not None:
					rests.append((int(rest.group(1)), float(rest.group(2))))
					named = named[:rest.start()]
				for group, name, milliseconds, _ in slowPartPattern.findall(named):
					part = group + ': ' + name
					partLines[part] += 1
					partWorst[part] = max(partWorst.get(part, 0.0), float(milliseconds))
					partTotals[part] += float(milliseconds)
		print(str(len(updates)) + ' lines, each the slowest since the line before, standing for ' + str(standing) + ' slow updates - ' + str(withCollections) + ' with a garbage collection in them')
		print('by job or object: ' + counted(jobs, subjectsListed * 2))
		if vikings:
			print('by viking: ' + counted(vikings, subjectsListed))
		print('parts named, by lines naming them (worst ms): ' + ', '.join(part + ' ' + str(count) + ' (' + amountText(partWorst[part]) + ')' for part, count in partLines.most_common(slowPartsListed)))
		# Lines ending with a count of their small parts name every part from 0.1ms up, so the parts most lines name are
		# mostly small ones
		if rests:
			print('parts named, by the ms they took in all: ' + ', '.join(part + ' ' + amountText(total) for part, total in partTotals.most_common(slowPartsListed)))
			print('parts only counted: ' + amountText(sum(count for count, _ in rests) / len(rests)) + ' a line on average, taking ' + amountText(sum(total for _, total in rests) / len(rests)) + 'ms, ' + amountText(max(total for _, total in rests)) + 'ms at most')
		print('slowest:')
		for entry, match in sorted(updates, key=lambda item: -float(item[1].group(3)))[:slowestListed]:
			print('    ' + entry.when() + ': ' + entry.text[:400])
	print('## Slow game lists')
	for scope, found in sorted(lists.items(), key=lambda item: -len(item[1])):
		worst = max(found, key=lambda item: int(item[1].group(2)))
		print(scope + ': ' + str(len(found)) + ' lines, ' + str(sum(1 for _, match in found if collectionCount(match.group(4)) > 0)) + ' with a garbage collection in them, the slowest ' + worst[1].group(2) + 'ms for ' + worst[1].group(3) + ' objects at ' + worst[0].when())
	if not lists:
		print('None')
	print()


def hitchTime(entry):
	"""
	Works out when a hitch came - the time its line gives, when it was written later, or else the line's own

	@param entry The hitch's entry
	@return An entry of the same line at the time the hitch came
	"""
	match = hitchPattern.match(entry.text)
	if match is None or match.group(2) is None:
		return(entry)
	clock = int(match.group(2)) * 3600 + int(match.group(3)) * 60 + int(match.group(4))
	# The line follows the hitch by seconds, which can take it past midnight
	elapsed = entry.elapsed - (entry.elapsed - clock) % 86400
	return(Entry(entry.lineNumber, entry.level, elapsed, (int(match.group(5)) if match.group(5) is not None else None), match.group(6), entry.text))


def hitchOthers(match):
	"""
	Works out how many hitches with no line of their own a hitch's line stands for

	@param match The match of hitchDetailPattern
	@return The count
	"""
	return(int(match.group(3)) - 1 if match.group(3) is not None else int(match.group(2) or 0))


def printHitches(entries):
	"""
	Prints the longest hitches with what was loaded and how much of the frame went on the vikings' AI and the pieces'
	wear and support, and a garbage collection in it - so a hitch the mod made shows apart from the game loading or
	collecting garbage

	@param entries The entries
	"""
	hitches = []
	for entry in entries:
		match = hitchDetailPattern.match(entry.text)
		if match is not None:
			hitches.append((hitchTime(entry), match))
	print('## Hitches, the longest ' + str(hitchesListed))
	if not hitches:
		print('None')
		print()
		return
	more = sum(hitchOthers(match) for _, match in hitches)
	vikingShare = sum(1 for _, match in hitches if int(match.group(7)) * 2 >= int(match.group(1)))
	collected = sum(1 for _, match in hitches if match.group(8) is not None)
	empty = sum(1 for _, match in hitches if match.group(4) == '0')
	print(str(len(hitches)) + ' written, standing for ' + str(len(hitches) + more) + ' - ' + str(vikingShare) + ' half or more the vikings\' AI, ' + str(collected) + ' with a garbage collection, ' + str(empty) + ' with no vikings loaded')
	print('line | real time | game time | ms | more since | vikings | objects | wear ms | vikings\' AI ms | garbage collections | heap MB in use of size')
	for entry, match in sorted(hitches, key=lambda item: -int(item[1].group(1)))[:hitchesListed]:
		total, _, _, vikings, objects, wear, ai, noted, used, heap = match.groups()
		print(' | '.join((str(entry.lineNumber), realClock(entry.elapsed), entry.gameTime(), total, str(hitchOthers(match)), vikings, objects, wear, ai, ('1' if noted == 'a' else (noted or '0')), used + ' of ' + heap)))
	print()


def printTimings(entries):
	"""
	Prints the lines timing something done once, like the stages of a city's build (see StepTimer in the mod)

	@param entries The entries
	"""
	print('## Timings of things done once')
	found = [entry for entry in entries if entry.kind.endswith(' timing')]
	for entry in found:
		print(entry.when() + ': ' + entry.text[:300])
	if not found:
		print('None')
	print()


def printPerf(entries):
	"""
	Prints how the game ran through the run, for the performance pass - each snapshot's frame rate, vikings' AI, garbage
	collections and heap, the costliest sections and those climbing, what allocated the most, the slow updates, the
	longest hitches and the timings of things done once

	@param entries The entries
	"""
	print('# Performance')
	for entry in entries:
		if entry.text.startswith('Perf: the game collects garbage') or perfTimedPattern.match(entry.text) is not None:
			print(entry.when() + ': ' + entry.text[len('Perf: '):])
	blocks = readPerfBlocks(entries)
	if blocks:
		printPerfSnapshots(blocks)
		printPerfSections(blocks)
		printPerfClimbing(blocks)
		printFrameSteps(blocks)
		printScripts(blocks)
		printPerfAllocations(blocks)
	else:
		print('No Perf lines')
		print()
	printSlowUpdates(entries)
	printHitches(entries)
	printTimings(entries)


def printVillages(entries):
	"""
	Prints the snapshots of each village at points spread through the run, a field to a line, so how the village fared
	over it shows - its vikings, houses, respawns, missing pieces, enemies and items lying around

	@param entries The entries
	"""
	villages = collections.OrderedDict()
	for entry in entries:
		if entry.kind == 'Snapshot of a village':
			villages.setdefault(entry.text.split(':')[0], []).append(entry)
	print('# Villages, at ' + str(samplesShown) + ' points through the run')
	for name, snapshots in villages.items():
		for entry in spread(snapshots, samplesShown):
			print(name + ', ' + entry.when())
			for field in entry.text.split(': ', 1)[1].split(' | '):
				print('    ' + field)
	if not villages:
		print('None')
	print()


def parseResourceItems(text):
	"""
	Reads the items in a count of resources or in what players moved

	@param text The items, like "Stone 20, Wood 115 (+15)", or "nothing"
	@return How many of each, by prefab name
	"""
	items = {}
	if text == 'nothing':
		return(items)
	for part in text.split(', '):
		match = resourceItemPattern.match(part.strip())
		if match is not None:
			items[match.group(1)] = int(match.group(2))
	return(items)


def readResources(entries):
	"""
	Reads each village's counts of its resources through the run (see ResourceLedger in the mod)

	@param entries The entries
	@return For each village, by its label, its counts in order - each the entry, when it was taken, how many of each
		item the village held, what players moved in since the count before, below 0 for what they took out, and how
		many of each item held were still in the stations, empty when the line doesn't say
	"""
	villages = collections.OrderedDict()
	for entry in entries:
		match = resourcesPattern.match(entry.text)
		if match is None:
			continue
		label, when, _, rest = match.groups()
		parts = rest.split('; ')
		moves = {}
		inStations = {}
		for part in parts[1:]:
			for prefix, sign in (('players put in ', 1), ('players took ', -1)):
				if part.startswith(prefix):
					for name, count in parseResourceItems(part[len(prefix):]).items():
						moves[name] = moves.get(name, 0) + sign * count
			for prefix in inStationsPrefixes:
				if part.startswith(prefix):
					for name, count in parseResourceItems(part[len(prefix):]).items():
						inStations[name] = inStations.get(name, 0) + count
		villages.setdefault(label, []).append((entry, when, parseResourceItems(parts[0]), moves, inStations))
	return(villages)


def signed(number):
	"""
	Writes a number with its sign

	@param number The number
	@return Like "+3", "-2" or "0"
	"""
	return(('+' if number > 0 else '') + str(number))


def resourceCell(now, before, moved, inStations):
	"""
	Writes one item's count in the table of a village's resources, with its change since the count before, the change
	without players when they moved any of it, and how much of it is still in the stations when any is

	@param now How many the village held
	@param before How many it held at the count before, or None for the first count
	@param moved How many players moved in since, below 0 for what they took out
	@param inStations How many of those held were still in the stations
	@return Like "115", "115 (+15)", "115 (+15, own +5)" or "115 (+15, 90 in stations)"
	"""
	notes = []
	if before is not None and (now != before or moved != 0):
		notes.append(signed(now - before))
		if moved != 0:
			notes.append('own ' + signed(now - before - moved))
	if inStations > 0:
		notes.append(str(inStations) + ' in stations')
	return(str(now) + ((' (' + ', '.join(notes) + ')') if notes else ''))


def printResources(entries):
	"""
	Prints each village's resources at the start of each game day, a row per item and a column per count, with the
	change since the count before, the change without what players moved and how much is in the stations, then the items
	the village used up or piled up the most on its own over the run - so a resource used faster than it's made, or one
	piling up, shows

	@param entries The entries
	"""
	print('# Resources, by village and game day')
	villages = readResources(entries)
	if not villages:
		print('None')
		print()
		return
	for label, counts in villages.items():
		names = sorted(set(name for _, _, items, _, _ in counts for name in items), key=str.lower)
		print(label + ', ' + str(len(counts)) + ' counts, the first at ' + counts[0][0].when())
		print('item | ' + ' | '.join(when for _, when, _, _, _ in counts) + ' | own change over the run | counts down, up')
		totalCells = []
		ownChanges = []
		for index, (_, _, items, moves, inStations) in enumerate(counts):
			before = (sum(counts[index - 1][2].values()) if index > 0 else None)
			totalCells.append(resourceCell(sum(items.values()), before, sum(moves.values()), sum(inStations.values())))
			if before is not None:
				ownChanges.append(sum(items.values()) - before - sum(moves.values()))
		print('all items | ' + ' | '.join(totalCells) + ' | ' + signed(sum(ownChanges)) + ' | ' + str(sum(1 for change in ownChanges if change < 0)) + ', ' + str(sum(1 for change in ownChanges if change > 0)))
		trends = []
		for name in names:
			cells = []
			own = 0
			down = 0
			up = 0
			for index, (_, _, items, moves, inStations) in enumerate(counts):
				now = items.get(name, 0)
				before = (counts[index - 1][2].get(name, 0) if index > 0 else None)
				moved = moves.get(name, 0)
				cells.append(resourceCell(now, before, moved, inStations.get(name, 0)))
				if before is not None:
					change = now - before - moved
					own += change
					down += (1 if change < 0 else 0)
					up += (1 if change > 0 else 0)
			trends.append((own, name, down, up))
			print(name + ' | ' + ' | '.join(cells) + ' | ' + signed(own) + ' | ' + str(down) + ', ' + str(up))
		if len(counts) > 1:
			falling = [trend for trend in sorted(trends) if trend[0] < 0][:resourceTrendsListed]
			rising = [trend for trend in sorted(trends, reverse=True) if trend[0] > 0][:resourceTrendsListed]
			print('Fell most on its own: ' + (', '.join(name + ' ' + signed(own) + ' (down at ' + str(down) + ' of ' + str(len(counts) - 1) + ' counts)' for own, name, down, _ in falling) if falling else 'nothing'))
			print('Rose most on its own: ' + (', '.join(name + ' ' + signed(own) + ' (up at ' + str(up) + ' of ' + str(len(counts) - 1) + ' counts)' for own, name, _, up in rising) if rising else 'nothing'))
		print()


def parseWorkdayParts(text):
	"""
	Reads the parts of a workday after its minutes at work, like "; at work: Hunt 6, Idle 3; finished: Hunt 2"

	@param text The parts, each after "; "
	@return Each part's amounts by what's counted, by the part's label, like {'at work': {'Hunt': 6.0, 'Idle': 3.0}}
	"""
	parts = {}
	for part in text.split('; '):
		if ': ' not in part:
			continue
		label, items = part.split(': ', 1)
		counts = {}
		if items != 'nothing':
			for item in items.split(', '):
				name, _, amount = item.rpartition(' ')
				try:
					counts[name] = float(amount)
				except ValueError:
					continue
		parts[label] = counts
	return(parts)


def readWorkdays(entries):
	"""
	Reads every city viking's workdays through the run (see VillageLife.LogWorkdayTick in the mod)

	@param entries The entries
	@return The workdays in order, each a dict of the entry, the viking, its profession, shift and profession taken up
		for the day, the game day the workday started on, how it ended, its minutes at work and with no work, and its
		parts (see parseWorkdayParts)
	"""
	workdays = []
	for entry in entries:
		match = workdayPattern.match(entry.text)
		if match is None:
			continue
		viking, role, day, _, how, work, noWork, rest = match.groups()
		roleMatch = workdayRolePattern.match(role)
		workdays.append({
			'entry': entry,
			'viking': viking,
			'profession': roleMatch.group(1),
			'shift': roleMatch.group(2),
			'taken': roleMatch.group(3),
			'day': int(day),
			'how': how,
			'work': float(work),
			'noWork': float(noWork),
			'parts': parseWorkdayParts(rest)
		})
	return(workdays)


def amountText(amount):
	"""
	Writes an amount - a whole number as it is, and anything else to one decimal place

	@param amount The amount
	@return Like "18" or "2.5"
	"""
	rounded = round(amount, 1)
	return(str(int(rounded)) if rounded == int(rounded) else str(rounded))


def madeCount(workday):
	"""
	Adds up what a workday made or brought in - every part but those in workdayNotMade

	@param workday The workday (see readWorkdays)
	@return The amount
	"""
	return(sum(sum(counts.values()) for label, counts in workday['parts'].items() if label not in workdayNotMade))


def printWorkdays(entries):
	"""
	Prints each profession's workdays by the game day they started on - how many vikings of it wrote one, their average
	minutes at work and the share of those with no work - then for each profession over the run, its jobs at work, the
	jobs it finished, what it made and brought in, and its workdays with no time at work or nothing made, so a
	profession falling behind on its work shows

	@param entries The entries
	"""
	print('# Workdays, by profession and game day')
	workdays = readWorkdays(entries)
	if not workdays:
		print('None')
		print()
		return
	days = sorted(set(workday['day'] for workday in workdays))
	professions = sorted(set(workday['profession'] for workday in workdays))
	print('Each cell is vikings x average minutes at work (share of them with no work), by the day the workday started')
	print('profession | ' + ' | '.join('day ' + str(day) for day in days))
	for profession in professions:
		cells = []
		for day in days:
			found = [workday for workday in workdays if workday['profession'] == profession and workday['day'] == day]
			if not found:
				cells.append('-')
				continue
			work = sum(workday['work'] for workday in found)
			noWork = sum(workday['noWork'] for workday in found)
			share = (str(round(100 * noWork / work)) + '%' if work > 0 else 'no work time')
			cells.append(str(len(found)) + ' x ' + amountText(work / len(found)) + ' (' + share + ')')
		print(profession + ' | ' + ' | '.join(cells))
	print()
	for profession in professions:
		found = [workday for workday in workdays if workday['profession'] == profession]
		work = sum(workday['work'] for workday in found)
		noWork = sum(workday['noWork'] for workday in found)
		totals = {}
		for workday in found:
			for label, counts in workday['parts'].items():
				bucket = totals.setdefault(label, collections.Counter())
				for name, amount in counts.items():
					bucket[name] += amount
		print(profession + ': ' + str(len(found)) + ' workdays by ' + str(len(set(workday['viking'] for workday in found))) + ' vikings, ' + amountText(work / len(found)) + ' minutes at work each on average, ' + (str(round(100 * noWork / work)) if work > 0 else '0') + '% of it with no work')
		for label in ('at work', 'finished', 'stopped', 'restocked'):
			if totals.get(label):
				print('    ' + label + ': ' + ', '.join(name + ' ' + amountText(amount) for name, amount in totals[label].most_common(workdayListed)))
		made = [(label, counts) for label, counts in totals.items() if counts and label not in workdayNotMade]
		for label, counts in made:
			print('    ' + label + ': ' + ', '.join(name + ' ' + amountText(amount) for name, amount in counts.most_common(workdayListed)))
		if not made:
			print('    made or brought in nothing')
		idle = [workday for workday in found if workday['work'] <= 0]
		empty = [workday for workday in found if workday['work'] > 0 and madeCount(workday) == 0]
		if idle:
			print('    no time at work: ' + ', '.join(workday['viking'] + ' on day ' + str(workday['day']) + ' (' + workday['how'] + ', ' + workday['entry'].when() + ')' for workday in idle[:workdayListed]) + ((', ' + str(len(idle) - workdayListed) + ' more') if len(idle) > workdayListed else ''))
		if empty:
			print('    at work but made or brought in nothing: ' + str(len(empty)) + ' of ' + str(len(found)) + ' workdays, like ' + ', '.join(workday['viking'] + ' on day ' + str(workday['day']) + ' (' + workday['entry'].when() + ')' for workday in empty[:3]))
	print()


def printFoodDays(entries):
	"""
	Prints whether each village kept itself fed each game day - the food and raw food its own work brought in, what was
	bought, what it used up and each one's own net, with the day's verdict and the food it had as the next day began -
	then how many days had each verdict, so a village that can't feed itself shows

	@param entries The entries
	"""
	print('# Food, by village and game day')
	villages = collections.OrderedDict()
	for entry in entries:
		match = foodDayPattern.match(entry.text)
		if match is not None:
			villages.setdefault(match.group(1), []).append((entry, match.groups()))
	if not villages:
		print('None')
		print()
		return
	for label, days in villages.items():
		print(label)
		print('day | food made | food bought | food used | food own net | raw made | raw bought | raw used | raw own net | meals gone without | verdict | food as the next day began')
		verdicts = collections.Counter()
		for entry, groups in days:
			_, day, foodMade, foodBought, _, foodUsed, _, foodNet, rawMade, rawBought, _, rawUsed, _, rawNet, verdict, without, now = groups
			verdicts[verdict] += 1
			shown = (now if len(now) <= exampleLength else now[:exampleLength] + '...')
			print(' | '.join((day, foodMade, foodBought, foodUsed, foodNet, rawMade, rawBought, rawUsed, rawNet, (without or '?'), verdict, shown)))
		print('Days by verdict: ' + counted(verdicts, len(verdicts)))
		print()


def printGoldDays(entries):
	"""
	Prints each village's coins each game day - what came in, what went out and the net, the coins it held as the next
	day began, their change since the count before and the part of it the noted flows don't account for - then the
	whole run's coins in and out, so a city spending more than it earns shows

	@param entries The entries
	"""
	print('# Gold, by village and game day')
	villages = collections.OrderedDict()
	for entry in entries:
		match = goldDayPattern.match(entry.text)
		if match is not None:
			villages.setdefault(match.group(1), []).append(match.groups())
	if not villages:
		print('None')
		print()
		return
	for label, days in villages.items():
		print(label)
		print('day | in | out | net | coins as the next day began | change since the count before | not noted')
		totalIn = 0
		totalOut = 0
		for _, day, coinsIn, coinsOut, net, count in days:
			totalIn += int(coinsIn)
			totalOut += int(coinsOut)
			held = goldCountPattern.match(count)
			if held is None:
				print(' | '.join((day, coinsIn, coinsOut, net, count, '-', '-')))
			else:
				print(' | '.join((day, coinsIn, coinsOut, net, held.group(1), (held.group(2) or 'first count'), (held.group(3) or '-'))))
		print('Over the run: in ' + str(totalIn) + ', out ' + str(totalOut) + ', net ' + signed(totalIn - totalOut))
		print()


def readGoals(entries):
	"""
	Reads each village's progress toward its goals through the run (see GoalLedger in the mod)

	@param entries The entries
	@return For each village, by its label, its lines in order - each a dict of the entry, the day and clock, each share
		as how many it has and how many are wanted, or None, by its name like "wood" or "belts", how many pieces of gear
		are at each quality as text, the pieces upgraded, the coins to spend, the vikings counted and away, the goal, the
		hours it has been the goal, the next step and why trips for gear waited
	"""
	villages = collections.OrderedDict()
	for entry in entries:
		match = goalsPattern.match(entry.text)
		if match is None:
			continue
		label, day, clock, rest = match.groups()
		found = {'entry': entry, 'day': int(day), 'clock': clock, 'shares': {}, 'qualities': '', 'upgraded': 0, 'budget': 0, 'vikings': '', 'goal': 'none', 'hours': 0, 'step': '', 'waiting': ''}
		for part in rest.split('; '):
			goal = goalPattern.match(part)
			if part.startswith('waiting: '):
				found['waiting'] = part[len('waiting: '):]
			elif part.startswith('Vikings '):
				found['vikings'] = part[len('Vikings '):]
			elif goal is not None:
				found['goal'], found['hours'], found['step'] = goal.group(1), int(goal.group(2)), goal.group(3)
			else:
				share = goalSharePattern.match(part)
				if share is None:
					continue
				name, has, of, qualities = share.groups()
				if name == 'upgraded':
					found['upgraded'] = int(has)
				elif name == 'coins to spend':
					found['budget'] = int(has)
				else:
					found['shares'][name] = (int(has), (int(of) if of is not None else None))
					found['qualities'] = (qualities or found['qualities'])
		villages.setdefault(label, []).append(found)
	return(villages)


def goalRows(lines):
	"""
	Lays out a village's progress toward its goals as a table - a row per day, with a column for each thing Haldor sells
	only when a village in its biome can buy it

	@param lines The village's lines (see readGoals)
	@return The headings, and each row's cells
	"""
	sold = [name for name in goalPurchases if any(name in line['shares'] for line in lines)]
	headings = ['day', 'wood', 'gear at full quality', 'by quality', 'upgraded since'] + sold + ['coins to spend', 'Vikings', 'goal', 'hours', 'next', 'trips waiting']
	rows = []
	for line in lines:
		shares = {name: (str(has) + ((' of ' + str(of)) if of is not None else '')) for name, (has, of) in line['shares'].items()}
		rows.append([str(line['day']) + ' ' + line['clock'], shares.get('wood', '-'), shares.get('gear at full quality', '-'), (line['qualities'] or '-'), str(line['upgraded'])] + [shares.get(name, '-') for name in sold] + [str(line['budget']), line['vikings'], line['goal'], str(line['hours']), (line['step'] or '-'), (line['waiting'].replace(' | ', '; ') or '-')])
	return(headings, rows)


def printGoals(entries):
	"""
	Prints each village's progress toward its goals as each game day began - its wood, its PC vikings' gear at full
	quality, who has what Haldor sells, the coins for it, how long it has worked toward its goal and why trips for gear
	waited - so progress that stalls shows

	@param entries The entries
	"""
	print('# Goals, by village and game day')
	villages = readGoals(entries)
	if not villages:
		print('None - the build may be from before the Goals lines')
		print()
		return
	for label, lines in villages.items():
		print(label)
		headings, rows = goalRows(lines)
		for row in [headings] + rows:
			print(' | '.join(row))
		print()


def printTotalsOverTime(entries):
	"""
	Prints each total's count at points spread through the run, so a count that stops growing, or grows faster than it
	should, shows - like meals eaten stalling while jobs to eat keep starting

	@param entries The entries
	"""
	blocks = []
	for entry in entries:
		if entry.kind == 'Totals' and not entry.text.startswith('Totals - '):
			blocks.append((entry, {}))
			continue
		match = totalPattern.match(entry.text)
		if match is not None and blocks:
			blocks[-1][1][match.group(1)] = match.group(2)
	picked = spread(blocks, samplesShown)
	categories = []
	for _, counts in blocks:
		for category in counts:
			if category not in categories:
				categories.append(category)
	print('# Totals, at ' + str(samplesShown) + ' points through the run')
	print('total | ' + ' | '.join(entry.gameTime() + ' (' + realClock(entry.elapsed) + ')' for entry, _ in picked))
	for category in categories:
		print(category + ' | ' + ' | '.join(counts.get(category, '-') for _, counts in picked))
	print()


def printGaps(entries):
	"""
	Prints the longest stretches the run wrote nothing in, which can be the game frozen or paused, or the village
	unloaded

	@param entries The entries
	"""
	gaps = []
	for before, after in zip(entries, entries[1:]):
		if after.elapsed - before.elapsed >= gapShortest:
			gaps.append((after.elapsed - before.elapsed, before, after))
	print('# Quiet stretches of ' + str(gapShortest) + 's or more')
	for gap, before, after in sorted(gaps, key=lambda item: -item[0])[:gapsListed]:
		print(str(round(gap)) + 's from ' + before.when() + ' to ' + after.when())
	if not gaps:
		print('None')
	print()


def printTotals(entries):
	"""
	Prints the last totals the run wrote, which count everything from its start

	@param entries The entries
	"""
	start = None
	for index, entry in enumerate(entries):
		if entry.kind == 'Totals' and not entry.text.startswith('Totals - '):
			start = index
	print('# Last totals')
	if start is None:
		print('None')
		return
	print(entries[start].when() + ': ' + entries[start].text)
	for entry in entries[start + 1:]:
		if not entry.text.startswith('Totals - '):
			break
		print(entry.text[len('Totals - '):])


def main():
	"""
	Reads the run asked for and prints its overview
	"""
	parser = argparse.ArgumentParser(description='Prints an overview of a Viking Villages test run')
	parser.add_argument('log', nargs='?', default='', help='The run\'s file, or its name in the test log folder - the newest there when left out')
	parser.add_argument('--valheim', default=os.environ.get('ValheimPath', defaultValheimPath), help='Valheim install folder')
	arguments = parser.parse_args()
	sys.stdout.reconfigure(encoding='utf-8')
	path = findLog(arguments.log, arguments.valheim)
	header, entries, ended = readRun(path)
	printRun(path, header, entries, ended)
	printBuild(arguments.valheim, header)
	printKinds(entries)
	printExceptions(entries)
	printSubjects(entries)
	printVikings(entries)
	printSnapshots(entries)
	printPerf(entries)
	printVillages(entries)
	printResources(entries)
	printFoodDays(entries)
	printGoldDays(entries)
	printGoals(entries)
	printWorkdays(entries)
	printGaps(entries)
	printTotalsOverTime(entries)
	printTotals(entries)


if __name__ == '__main__':
	main()
