"""
Writes a daily summary of a Viking Villages test run as a Markdown document, for the vv-triage-testlog skill - an
table of each village's progress toward its goals, an overview of each city profession across every game day, from the
Workday lines, with the quests its vikings went on, then an overview of each game day as a whole: whether each village
fed itself, each city's work orders against what got done, the quests picked and who went, its workdays by profession,
the deaths and newcomers, the warnings, how the game ran, what the village's resources did and what the totals grew by

Usage:
	python -P .claude/skills/vv-triage-testlog/scripts/daily.py [log] > daily.md

The log is found as overview.py finds it - a path, the name of a run's file in BepInEx\\VikingVillagesTestLog like
testlog-1 or testlog-2.log, or with none given, the newest file there
"""

import argparse
import collections
import os
import re
import sys

# The overview's parsing is shared, and -P leaves this script's folder off the path
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import overview

# The professions whose work makes or brings in something counted, so a workday at work making nothing is idle - the
# others (Watch, Farm Guard, Merchant, Tavernkeeper, Jarl, Adventurer) show their work as time on their jobs
makerProfessions = ('Hunter', 'Woodcutter', 'Forager', 'Farmer', 'Chef', 'Baker', 'Brewer', 'Smith', 'Weaver')

# The share of time at work with no work, in percent, that counts as idle
noWorkIdle = 40

# How long an order still open as the day ended has to have been open, in game hours, to count as behind
staleOrderHours = 12

# How many things a cell or a list names at most
cellListed = 3
listListed = 6

# The totals shown for each day, by what they grew by that day, in this order
dayTotals = (
	'Eaten',
	'Eaten from own food in a city',
	'Harvested from the fields',
	'Planted in the fields',
	'Gathered',
	'Cooked',
	'Made at the cauldron and food preparation table',
	'Made at the villages\' smelters, mills and wheels',
	'Crafted',
	'Put in chests',
	'Bought from traders',
	'Food brought back by runs',
	'Killed by vikings',
	'Damage taken by vikings',
	'Viking deaths by cause',
	'Jobs finished',
	'Jobs stopped before finishing',
	'City vikings working late, by profession',
	'City vikings\' late work, by profession and how it ended',
	'Game hours working late, by profession',
	'Stuck, by job',
	'Walks given up, by job',
	'Couldn\'t reach, by job',
	'Mead bases not made, by what they lacked',
	'City crafts not made, by what they lacked',
	'Game',
	'Slow updates'
)

# Where a list of counts breaks between two things - after a count, before something not starting with a digit or
# before the "27 more" its end lumps together, so a name with a comma and a count in it stays whole
countsBreak = re.compile(r'(?<=\d), (?=[^\d\s]|\d+ more )')

# The end of a totals line's list, like "27 more 105" for the 27 smallest things counted, whose count changes between
# blocks so it can't be compared
moreName = re.compile(r'^\d+ more$')

# A totals line, with its category, total and what it counted
totalLinePattern = re.compile(r'^Totals - (.+?): (-?[\d.]+)(?: - (.*))?$')

# A city's watch over a game day (see CityWatchLog.CheckDay in the mod), with its label, the day and the shifts, and one
# of those shifts, with its name, how many were on watch on average of how many it should have, the fewest at once, the
# share of the time it had fewer, how many were at work on average and how many of its vikings were seen
watchDayPattern = re.compile(r'^Watch day: (.+?) on day (\d+) - (.*)$')
shiftPattern = re.compile(r'^(\w+) shift ([\d.]+) of (\d+) on watch on average, (\d+) at the fewest, short (\d+)% of the time, ([\d.]+) at work, (\d+) vikings? seen$')

# The share of a shift's watch, in percent, with fewer on watch than it should have that counts as short-handed
watchShortShare = 25

# A city's work orders over a game day (see CityOrderLog.CheckDay in the mod), with its label, the day, the game hours
# it wasn't loaded and the orders, and one of those orders, with its kind and item, its profession, the most it asked
# for at once, how much was done, how many times it closed of the times it opened, the longest it stayed open, whether
# it was open as its profession's work ended and how long it had been open when still open - the parts after "done"
# only in builds that time the orders
ordersDayPattern = re.compile(r'^Orders day: (.+?) on day (\d+)(?: \(not loaded for ([\d.]+) hours?\))? - (.*)$')
orderPattern = re.compile(r'^(.+?)(?: \(([A-Za-z ]+)\))? wanted (\d+), done (\d+)(?:, closed (\d+) of (\d+) times?, open ([\d.]+) hours? at most)?(, open as work ended)?(?:, still open after ([\d.]+) hours?)?$')

# A village picking a quest (see VillageQuests.Pick in the mod), with the village's position, the quest's kind, what
# it's for, the vikings going and whether it waits for the morning
questPickPattern = re.compile(r'^Quest: the village at (\([^)]*\)) picked (\w+)(?: for (\S+))? with (.+?)(, waiting for the morning)?(?: - .*)?$')


def cell(text):
	"""
	Makes text safe for a Markdown table's cell

	@param text The text
	@return The text with its pipes escaped
	"""
	return(str(text).replace('|', '\\|'))


def amount(number):
	"""
	Writes an amount - a whole number as it is, and anything else to one decimal place

	@param number The amount
	@return Like "18" or "2.5"
	"""
	return(overview.amountText(number))


def listText(counter, listed):
	"""
	Writes the biggest things a counter counted, with their amounts

	@param counter The counter
	@param listed How many to write at most
	@return Like "Hunt 6, Idle 2.5, 3 more", or "nothing"
	"""
	items = [(name, count) for name, count in counter.most_common() if count > 0]
	if not items:
		return('nothing')
	text = ', '.join(name + ' ' + amount(count) for name, count in items[:listed])
	return(text + ((', ' + str(len(items) - listed) + ' more') if len(items) > listed else ''))


def parseCounts(text):
	"""
	Reads a list of counts, like a totals line's "Lox 14, piece_chest at (4237 5436 44) 19", leaving out the smallest
	things lumped together at its end

	@param text The list
	@return The amount of each thing, by its name
	"""
	counts = collections.Counter()
	if not text:
		return(counts)
	for item in countsBreak.split(text):
		name, _, number = item.rpartition(' ')
		if moreName.match(name):
			continue
		try:
			counts[name] += float(number)
		except ValueError:
			continue
	return(counts)


def sumParts(workdays):
	"""
	Adds up the parts of workdays, like their minutes on each job at work and what they made

	@param workdays The workdays (see overview.readWorkdays)
	@return Each part's amounts by what's counted, by the part's label
	"""
	totals = collections.OrderedDict()
	for workday in workdays:
		for label, counts in workday['parts'].items():
			bucket = totals.setdefault(label, collections.Counter())
			for name, count in counts.items():
				bucket[name] += count
	return(totals)


def madeText(totals):
	"""
	Writes what workdays made or brought in, as each part's sum

	@param totals The workdays' parts added up (see sumParts)
	@return Like "harvested 40, put in chests 38", or "nothing"
	"""
	made = [(label, sum(counts.values())) for label, counts in totals.items() if label not in overview.workdayNotMade and sum(counts.values()) > 0]
	if not made:
		return('nothing')
	return(', '.join(label + ' ' + amount(count) for label, count in sorted(made, key=lambda item: -item[1])))


def plural(count, noun):
	"""
	Writes a count with its noun, adding an s for any count but one

	@param count The count
	@param noun The noun for one, like "viking"
	@return Like "1 viking" or "4 vikings"
	"""
	return(str(count) + ' ' + noun + ('' if count == 1 else 's'))


def isWhole(workday, partialDay):
	"""
	Tells whether a workday ran its whole course in the run - not on a first game day the run started partway through,
	when the workday may have begun after work was over, and not ended by the run's end

	@param workday The workday
	@param partialDay The run's first game day when it started partway through, or None
	@return Whether it's whole
	"""
	return(workday['day'] != partialDay and workday['how'] != 'as the run ended')


def idle(profession, workdays, partialDay):
	"""
	Works out what says a profession sat idle over some workdays - a large share of its time at work with no work,
	workdays with no time at work, or for a profession that makes something, at work but making nothing on at least half
	its workdays - from its whole workdays only (see isWhole)

	@param profession The profession
	@param workdays Its workdays
	@param partialDay The run's first game day when it started partway through, or None
	@return What says so, like ["52% of the time at work with no work"], or nothing
	"""
	reasons = []
	workdays = [workday for workday in workdays if isWhole(workday, partialDay)]
	if not workdays:
		return(reasons)
	work = sum(workday['work'] for workday in workdays)
	noWork = sum(workday['noWork'] for workday in workdays)
	if work > 0 and 100 * noWork / work >= noWorkIdle:
		reasons.append(str(round(100 * noWork / work)) + '% of the time at work with no work')
	absent = [workday for workday in workdays if workday['work'] <= 0]
	if absent:
		reasons.append(str(len(absent)) + ' of ' + str(len(workdays)) + ' workdays with no time at work')
	working = [workday for workday in workdays if workday['work'] > 0]
	empty = [workday for workday in working if overview.madeCount(workday) == 0]
	if profession in makerProfessions and working and 2 * len(empty) >= len(working):
		reasons.append('made or brought in nothing on ' + str(len(empty)) + ' of ' + str(len(working)) + ' workdays at work')
	return(reasons)


def behind(profession, days, orderDays, watchDays):
	"""
	Works out what says a profession fell behind on game days - its work orders still open as its work time ended or
	left open for staleOrderHours or more, and for the Watch, its shifts short-handed (see shortShifts). Only builds that
	time the orders and log the watch say so

	@param profession The profession
	@param days The game days
	@param orderDays The order days by game day
	@param watchDays The watch days by game day
	@return What says so, like ["open as work ended: Make Bread, Make LoxPie (day 41)"], or nothing
	"""
	reasons = []
	for day in days:
		onDay = ' (day ' + str(day) + ')' if len(days) > 1 else ''
		orders = [order for _, _, _, cityOrders in orderDays.get(day, []) for order in cityOrders if order['profession'] == profession]
		late = [order['name'] for order in orders if order['workEnded']]
		if late:
			reasons.append('open as work ended: ' + ', '.join(late[:cellListed]) + ((', ' + str(len(late) - cellListed) + ' more') if len(late) > cellListed else '') + onDay)
		stale = [order for order in orders if order['stillOpen'] is not None and order['stillOpen'] >= staleOrderHours and not order['workEnded']]
		if stale:
			reasons.append('still open as the day ended: ' + ', '.join(order['name'] + ' ' + amount(order['stillOpen']) + 'h' for order in stale[:cellListed]) + onDay)
		if profession == 'Watch':
			for _, label, shifts in watchDays.get(day, []):
				for name in shortShifts(shifts):
					shift = next(found for found in shifts if found['name'] == name)
					reasons.append(name + ' shift short-handed ' + str(shift['short']) + '% of its watch, ' + amount(shift['onWatch']) + ' of ' + str(shift['should']) + ' on average' + onDay)
	return(reasons)


def workSummary(workdays):
	"""
	Writes workdays' count, vikings and average minutes at work with the share of them with no work

	@param workdays The workdays
	@return Like "12 workdays by 4 vikings, 18 minutes at work each on average, 9% of it with no work"
	"""
	work = sum(workday['work'] for workday in workdays)
	noWork = sum(workday['noWork'] for workday in workdays)
	vikings = len(set(workday['viking'] for workday in workdays))
	share = ((str(round(100 * noWork / work)) + '%') if work > 0 else 'none')
	return(plural(len(workdays), 'workday') + ' by ' + plural(vikings, 'viking') + ', ' + amount(work / len(workdays)) + ' minutes at work each on average, ' + share + ' of it with no work')


def fpsAverage(snapshots):
	"""
	Averages the frame rate of snapshots, leaving out those that couldn't give one, like the one written as the run starts

	@param snapshots The snapshots' matches (see overview.snapshotPattern)
	@return Like "58.2", or None when none gave a frame rate
	"""
	rates = []
	for match in snapshots:
		try:
			rates.append(float(match.group(1)))
		except ValueError:
			continue
	return((amount(sum(rates) / len(rates))) if rates else None)


def dayBounds(entries):
	"""
	Finds the game days the run wrote lines on, with the game time of the first and last line on each

	@param entries The entries
	@return The first and last game time by game day, in order
	"""
	bounds = collections.OrderedDict()
	for entry in entries:
		if entry.day is None:
			continue
		if entry.day not in bounds:
			bounds[entry.day] = [entry.clock, entry.clock]
		bounds[entry.day][1] = entry.clock
	return(bounds)


def readTotalsBlocks(entries):
	"""
	Reads each totals block the snapshots wrote, which count from the start of the run

	@param entries The entries
	@return The blocks in order, each the entry heading it and the total and counts of each category, by its name
	"""
	blocks = []
	for entry in entries:
		if entry.kind != 'Totals':
			continue
		if not entry.text.startswith('Totals - '):
			blocks.append((entry, {}))
			continue
		match = totalLinePattern.match(entry.text)
		if match is not None and blocks:
			blocks[-1][1][match.group(1)] = (float(match.group(2)), parseCounts(match.group(3)))
	return(blocks)


def dayGrowth(blocks, day):
	"""
	Works out what each total grew by over a game day - from the last totals before the day to the last on it, so the
	stretch is about a day but follows the snapshots rather than midnight

	@param blocks The totals blocks (see readTotalsBlocks)
	@param day The game day
	@return The entries the stretch starts and ends at (the first None when it starts at the run's start), and each
		category's growth and counts' growth by its name, or None when no totals were written on the day
	"""
	before = [block for block in blocks if block[0].day is not None and block[0].day < day]
	on = [block for block in blocks if block[0].day == day]
	if not on:
		return(None)
	start = (before[-1] if before else (None, {}))
	end = on[-1]
	growth = {}
	for category, (total, counts) in end[1].items():
		startTotal, startCounts = start[1].get(category, (0.0, collections.Counter()))
		# A total smaller than before means the totals started over
		if total < startTotal:
			startTotal, startCounts = 0.0, collections.Counter()
		grown = collections.Counter({name: count - startCounts.get(name, 0) for name, count in counts.items() if count - startCounts.get(name, 0) > 0})
		if total - startTotal > 0:
			growth[category] = (total - startTotal, grown)
	return(start[0], end[0], growth)


def readFoodDays(entries):
	"""
	Reads each village's food days (see FoodLedger.CheckDay in the mod)

	@param entries The entries
	@return By game day, each village's food day - the entry and the matched fields
	"""
	days = collections.defaultdict(list)
	for entry in entries:
		match = overview.foodDayPattern.match(entry.text)
		if match is not None:
			days[int(match.group(2))].append((entry, match.groups()))
	return(days)


def readGoldDays(entries):
	"""
	Reads each village's gold days (see GoldLedger.CheckDay in the mod), with the day's flows where they were written

	@param entries The entries
	@return By game day, each village's gold day - the entry, the matched fields and the day's flows, or None when it
		moved no coins
	"""
	flows = {}
	for entry in entries:
		match = overview.goldFlowPattern.match(entry.text)
		if match is not None:
			flows[(int(match.group(1)), match.group(2))] = match.group(3)
	days = collections.defaultdict(list)
	for entry in entries:
		match = overview.goldDayPattern.match(entry.text)
		if match is not None:
			day = int(match.group(2))
			days[day].append((entry, match.groups(), flows.get((day, match.group(1)))))
	return(days)


def readQuests(entries, workdays):
	"""
	Reads the quests each village picked, with the profession of each viking going - their own, from their workdays,
	and the one they took up for that day when they did

	@param entries The entries
	@param workdays The workdays
	@return By game day, each quest picked - a dict of the entry, the village, its label (like "Forage for Cloudberry")
	and its vikings, each a dict of the name, profession and profession taken up for the day or None
	"""
	professions = {}
	taken = {}
	for workday in workdays:
		professions[workday['viking']] = workday['profession']
		if workday['taken']:
			taken[(workday['viking'], workday['day'])] = workday['taken']
	quests = collections.defaultdict(list)
	for entry in entries:
		match = questPickPattern.match(entry.text)
		if match is None:
			continue
		village, kind, item, names, _ = match.groups()
		vikings = []
		for name in names.split(', '):
			vikings.append({'name': name, 'profession': professions.get(name), 'taken': taken.get((name, entry.day))})
		quests[entry.day].append({'entry': entry, 'village': village, 'label': (kind + ((' for ' + item) if item else '')), 'vikings': vikings})
	return(quests)


def questsOf(quests, profession):
	"""
	Counts the quests some of a profession's vikings went on, by what they were, each quest once however many of them
	went

	@param quests The quests
	@param profession The profession
	@return The counter
	"""
	counter = collections.Counter()
	for quest in quests:
		if any(viking['profession'] == profession for viking in quest['vikings']):
			counter[quest['label']] += 1
	return(counter)


def questGoers(quest):
	"""
	Writes who went on a quest by profession, with those who took up another for the day

	@param quest The quest
	@return Like "Adventurer 2 (1 as Hunter for the day), Merchant 1"
	"""
	counts = collections.Counter()
	asTaken = collections.defaultdict(collections.Counter)
	for viking in quest['vikings']:
		profession = (viking['profession'] or 'no workday')
		counts[profession] += 1
		if viking['taken']:
			asTaken[profession][viking['taken']] += 1
	parts = []
	for profession, count in counts.most_common():
		extra = ', '.join(str(number) + ' as ' + name + ' for the day' for name, number in asTaken[profession].most_common())
		parts.append(profession + ' ' + str(count) + ((' (' + extra + ')') if extra else ''))
	return(', '.join(parts))


def writeDayQuests(dayQuests):
	"""
	Writes the quests each village picked on a game day, with who went by profession

	@param dayQuests The day's quests
	"""
	if not dayQuests:
		print('- **Quests picked:** none')
		return
	byVillage = collections.defaultdict(list)
	for quest in dayQuests:
		byVillage[quest['village']].append(quest)
	for village, picked in byVillage.items():
		print('- **Quests picked, the village at ' + village + ':** ' + '; '.join(quest['label'] + ' at ' + quest['entry'].gameTime().split(' ')[-1] + ' - ' + questGoers(quest) + ' (line ' + str(quest['entry'].lineNumber) + ')' for quest in picked))


def readOrderDays(entries):
	"""
	Reads each city's work orders over each game day (see CityOrderLog.CheckDay in the mod)

	@param entries The entries
	@return By game day, each city's orders - the entry, its label, the game hours it wasn't loaded (0 when it was
		throughout or the build doesn't say) and its orders (see readOrder)
	"""
	days = collections.defaultdict(list)
	for entry in entries:
		match = ordersDayPattern.match(entry.text)
		if match is None:
			continue
		orders = []
		for part in match.group(4).split('; '):
			order = readOrder(part)
			if order is not None:
				orders.append(order)
		days[int(match.group(2))].append((entry, match.group(1), float(match.group(3) or 0), orders))
	return(days)


def readOrder(text):
	"""
	Reads one order of an Orders day line

	@param text The order, like "Make Bread (Baker) wanted 120, done 80, closed 2 of 3 times, open 5.2 hours at most,
		open as work ended"
	@return The order's name, profession (None when the build doesn't say), most wanted at once, amount done, times
		opened and closed and the longest it stayed open (None when the build doesn't time the orders), whether it was
		open as work ended, and the hours it had been open when still open as the day ended (None when it wasn't), or
		None for text that isn't an order
	"""
	match = orderPattern.match(text)
	if match is None:
		return(None)
	return({
		'name': match.group(1),
		'profession': match.group(2),
		'wanted': int(match.group(3)),
		'done': int(match.group(4)),
		'closed': (int(match.group(5)) if match.group(5) is not None else None),
		'opened': (int(match.group(6)) if match.group(6) is not None else None),
		'longest': (float(match.group(7)) if match.group(7) is not None else None),
		'workEnded': (match.group(8) is not None),
		'stillOpen': (float(match.group(9)) if match.group(9) is not None else None)
	})


def ordersDoneText(orders):
	"""
	Says how many of a city's orders over a day were done in full - those that asked for something - and how many were
	open as their profession's work ended

	@param orders The orders (see readOrder)
	@return Like "3 of 7 orders done in full, 2 open as work ended"
	"""
	wanted = [order for order in orders if order['wanted'] > 0]
	text = str(sum(1 for order in wanted if order['done'] >= order['wanted'])) + ' of ' + plural(len(wanted), 'order') + ' done in full'
	late = sum(1 for order in orders if order['workEnded'])
	return(text + ((', ' + str(late) + ' open as work ended') if late else ''))


def orderText(order):
	"""
	Writes one order for the day's list - how much was done of the most it asked for at once, then when the build times
	the orders, the longest it stayed open, whether it was open as work ended and how long it had been open when still
	open as the day ended

	@param order The order (see readOrder)
	@return Like "Make Bread (Baker) 80 of 120, open 5.2h at most, open as work ended, still open after 7.1h"
	"""
	text = order['name'] + ((' (' + order['profession'] + ')') if order['profession'] else '') + ' ' + str(order['done']) + ' of ' + str(order['wanted'])
	if order['longest'] is not None:
		text += ', open ' + amount(order['longest']) + 'h at most'
	if order['workEnded']:
		text += ', open as work ended'
	if order['stillOpen'] is not None:
		text += ', still open after ' + amount(order['stillOpen']) + 'h'
	return(text)


def writeDayOrders(orderDays):
	"""
	Writes each city's work orders over a game day - the most each asked for at once against how much was done and how
	long each stayed open, those open as work ended first, then those that fell furthest short

	@param orderDays The day's order days - each the entry, the city's label, the game hours it wasn't loaded and its
		orders
	"""
	for entry, label, unloaded, orders in orderDays:
		ordered = sorted(orders, key=lambda order: (not order['workEnded'], -(order['wanted'] - min(order['wanted'], order['done'])), order['name']))
		listed = ', '.join(orderText(order) for order in ordered)
		missing = ((', not loaded for ' + amount(unloaded) + ' hours') if unloaded > 0 else '')
		print('- **Orders, ' + label + ':** ' + ordersDoneText(orders) + missing + ' (line ' + str(entry.lineNumber) + ') - done of the most wanted at once: ' + (listed if listed else 'none'))


def readWatchDays(entries):
	"""
	Reads each city's watch over each game day (see CityWatchLog.CheckDay in the mod)

	@param entries The entries
	@return By game day, each city's watch - the entry, its label and its shifts: each one's name, average on watch, how
		many it should have, fewest on watch, share of the time short in percent, average at work and vikings seen
	"""
	days = collections.defaultdict(list)
	for entry in entries:
		match = watchDayPattern.match(entry.text)
		if match is None:
			continue
		shifts = []
		for part in match.group(3).split('; '):
			shift = shiftPattern.match(part)
			if shift is not None:
				shifts.append({
					'name': shift.group(1),
					'onWatch': float(shift.group(2)),
					'should': int(shift.group(3)),
					'fewest': int(shift.group(4)),
					'short': int(shift.group(5)),
					'atWork': float(shift.group(6)),
					'vikings': int(shift.group(7))
				})
		days[int(match.group(2))].append((entry, match.group(1), shifts))
	return(days)


def shortShifts(shifts):
	"""
	Finds the shifts short-handed for much of their watch (see watchShortShare)

	@param shifts A city's shifts over a day (see readWatchDays)
	@return Their names
	"""
	return([shift['name'] for shift in shifts if shift['short'] >= watchShortShare])


def writeDayWatch(watchDays):
	"""
	Writes how well each city's watch shifts kept their posts over a game day

	@param watchDays The day's watch days - each the entry, the city's label and its shifts
	"""
	for entry, label, shifts in watchDays:
		listed = ', '.join(shift['name'] + ' ' + amount(shift['onWatch']) + ' of ' + str(shift['should']) + ' (fewest ' + str(shift['fewest']) + ', short ' + str(shift['short']) + '% of the time, ' + amount(shift['atWork']) + ' at work, ' + plural(shift['vikings'], 'viking') + ')' for shift in shifts)
		short = shortShifts(shifts)
		print('- **Watch, ' + label + ':** ' + (('short-handed: ' + ', '.join(short)) if short else 'every shift kept its posts') + ' (line ' + str(entry.lineNumber) + ') - on watch on average: ' + (listed if listed else 'none'))


def resourceChanges(villages, day):
	"""
	Works out what each village's resources did over a game day - between its count at the start of the day and the
	next, without what players moved in or out

	@param villages Each village's counts (see overview.readResources)
	@param day The game day
	@return Each village's label, the game time of the count it ends at, its whole change on its own, and the items that
		fell and rose most on their own
	"""
	changes = []
	for label, counts in villages.items():
		for (entry, _, before, _, _), (nextEntry, nextWhen, now, moves, _) in zip(counts, counts[1:]):
			if entry.day != day:
				continue
			own = collections.Counter()
			for name in set(before) | set(now):
				change = now.get(name, 0) - before.get(name, 0) - moves.get(name, 0)
				if change != 0:
					own[name] = change
			falling = sorted((item for item in own.items() if item[1] < 0), key=lambda item: item[1])[:listListed]
			rising = sorted((item for item in own.items() if item[1] > 0), key=lambda item: -item[1])[:listListed]
			changes.append((label, nextWhen, sum(own.values()), falling, rising))
			break
	return(changes)


def writeHeader(path, header, entries, ended, workdays, foodDays):
	"""
	Writes the document's title, what run it's of and how the run went, and the space for triage's summary

	@param path The run's file
	@param header The run's header lines
	@param entries The entries
	@param ended The Ended line, or None
	@param workdays The workdays
	@param foodDays The food days by game day
	"""
	print('# Daily summary of ' + os.path.basename(path))
	print()
	print('- **Run:** ' + path)
	if header:
		print('- **Village:** ' + header[0])
	if entries:
		days = [entry.day for entry in entries if entry.day is not None]
		print('- **Ran:** ' + entries[0].when() + ' to ' + entries[-1].when() + ', ' + str(round((entries[-1].elapsed - entries[0].elapsed) / 60)) + ' minutes' + ((', game days ' + str(days[0]) + ' to ' + str(days[-1])) if days else ''))
	print('- **Ended:** ' + (ended[len('Ended: '):] if ended is not None else 'no Ended line - the game may have crashed or closed without ending the run, or it is still going'))
	print('- **Workdays:** ' + str(len(workdays)) + ' by ' + str(len(set(workday['viking'] for workday in workdays))) + ' city vikings, each written as the viking went to bed, after two game days without bed, or as the run ended - a workday counts under the game day it started on')
	print('- **Food days:** ' + str(sum(len(found) for found in foodDays.values())) + ', each written as the next game day began')
	print()
	print('## In short')
	print()
	print('Not written yet - triage writes a few lines here on which professions kept at their work and which fell behind, and on which days, whether each village fed itself, and the days that went worst and why, naming the triage file\'s issues')
	print()


def writeGoals(entries):
	"""
	Writes each village's progress toward its goals, a row per game day (see overview.goalRows)

	@param entries The entries
	"""
	print('## Goals')
	print()
	villages = overview.readGoals(entries)
	if not villages:
		print('None written - the build may be from before the Goals lines')
		print()
		return
	for label, lines in villages.items():
		print('### ' + label)
		print()
		headings, rows = overview.goalRows(lines)
		print(' | '.join(headings))
		print(' | '.join('---' for _ in headings))
		for row in rows:
			print(' | '.join(cell(text) for text in row))
		print()


def writeProfessions(workdays, partialDay, orderDays, watchDays, quests):
	"""
	Writes an overview of each profession across every game day - a row per day with its workdays, time at work, jobs,
	what it made, the quests its vikings went on, what says it sat idle and what says it fell behind, then the whole
	run's jobs, output, kills, quests and the workdays it sat idle

	@param workdays The workdays
	@param partialDay The run's first game day when it started partway through, or None
	@param orderDays The order days by game day
	@param watchDays The watch days by game day
	@param quests The quests picked by game day
	"""
	print('## Professions')
	print()
	if not workdays:
		print('No workdays - the run wrote no `Workday:` lines, so it had no city, or its build is older than the workday logging')
		print()
		return
	print('Each row is the workdays that started on that game day. Minutes at work are each workday\'s average, and "no work" is the share of them spent with no work to do (Idle, Stroll, Sit, Talk and the like). ' + ', '.join(makerProfessions) + ' make or bring in what\'s counted; the others show their work as time on their jobs. "Idle" is a large share of the time at work with no work, workdays with no time at work, or making nothing, leaving out the workdays cut short by the run - on a first day it started partway through, or ended by its end. "Behind" is its work orders still open as its work time ended or left open ' + str(staleOrderHours) + ' game hours or more, and for the Watch, shifts short-handed for ' + str(watchShortShare) + '% of their watch or more. Idle and behind on the same day means it had work it didn\'t pick up')
	print()
	professions = sorted(set(workday['profession'] for workday in workdays))
	for profession in professions:
		found = [workday for workday in workdays if workday['profession'] == profession]
		whole = [workday for workday in found if isWhole(workday, partialDay)]
		days = sorted(set(workday['day'] for workday in found))
		idleReasons = idle(profession, found, partialDay)
		behindReasons = behind(profession, sorted(set(days) | set(orderDays) | set(watchDays)), orderDays, watchDays)
		verdict = []
		if idleReasons:
			verdict.append('idle: ' + '; '.join(idleReasons))
		if behindReasons:
			verdict.append('behind: ' + '; '.join(behindReasons))
		print('### ' + profession)
		print()
		print('In short: ' + workSummary(found) + ', over game days ' + str(days[0]) + ' to ' + str(days[-1]) + ' - ' + (' - '.join(verdict) if verdict else 'nothing says it sat idle or fell behind'))
		print()
		print('day | workdays | vikings | minutes at work | no work | jobs at work | finished | made or brought in | quests picked | idle | behind')
		print('--- | --- | --- | --- | --- | --- | --- | --- | --- | --- | ---')
		for day in days:
			onDay = [workday for workday in found if workday['day'] == day]
			totals = sumParts(onDay)
			work = sum(workday['work'] for workday in onDay)
			noWork = sum(workday['noWork'] for workday in onDay)
			share = ((str(round(100 * noWork / work)) + '%') if work > 0 else '-')
			dayIdle = idle(profession, onDay, partialDay)
			dayBehind = behind(profession, [day], orderDays, watchDays)
			dayQuests = questsOf(quests.get(day, []), profession)
			row = (str(day), str(len(onDay)), str(len(set(workday['viking'] for workday in onDay))), amount(work / len(onDay)), share, listText(totals.get('at work', collections.Counter()), cellListed), listText(totals.get('finished', collections.Counter()), cellListed), madeText(totals), (listText(dayQuests, cellListed) if dayQuests else '-'), ('; '.join(dayIdle) if dayIdle else '-'), ('; '.join(dayBehind) if dayBehind else '-'))
			print(' | '.join(cell(text) for text in row))
		print()
		totals = sumParts(found)
		print('Over the run:')
		print()
		for label in ('at work', 'finished', 'stopped'):
			print('- **' + label[0].upper() + label[1:] + ':** ' + listText(totals.get(label, collections.Counter()), listListed))
		made = [(label, counts) for label, counts in totals.items() if label not in overview.workdayNotMade and sum(counts.values()) > 0]
		for label, counts in made:
			print('- **' + label[0].upper() + label[1:] + ':** ' + listText(counts, listListed))
		if not made:
			print('- **Made or brought in:** nothing')
		if totals.get('restocked'):
			print('- **Took from home for itself:** ' + listText(totals['restocked'], listListed))
		runQuests = questsOf([quest for picked in quests.values() for quest in picked], profession)
		if runQuests:
			print('- **Quests picked:** ' + listText(runQuests, listListed))
		print('- **Other time:** ' + listText(totals.get('other time', collections.Counter()), listListed))
		shifts = collections.Counter(workday['shift'] for workday in found if workday['shift'])
		if shifts:
			print('- **Shifts:** ' + listText(shifts, listListed))
		taken = collections.Counter(workday['taken'] for workday in found if workday['taken'])
		if taken:
			print('- **Took up for the day:** ' + listText(taken, listListed))
		absent = [workday for workday in whole if workday['work'] <= 0]
		if absent:
			print('- **No time at work:** ' + ', '.join(workday['viking'] + ' on day ' + str(workday['day']) + ' (' + workday['how'] + ', line ' + str(workday['entry'].lineNumber) + ')' for workday in absent[:listListed]) + ((', ' + str(len(absent) - listListed) + ' more') if len(absent) > listListed else ''))
		empty = [workday for workday in whole if workday['work'] > 0 and overview.madeCount(workday) == 0]
		if empty and profession in makerProfessions:
			print('- **At work but made or brought in nothing:** ' + str(len(empty)) + ' of ' + plural(len(whole), 'whole workday') + ', like ' + ', '.join(workday['viking'] + ' on day ' + str(workday['day']) + ' (line ' + str(workday['entry'].lineNumber) + ')' for workday in empty[:cellListed]))
		if len(whole) < len(found):
			print('- **Cut short by the run:** ' + plural(len(found) - len(whole), 'workday'))
		print()


def writeDayFood(foodDays):
	"""
	Writes whether each village fed itself on a game day

	@param foodDays The day's food days - each the entry and the matched fields
	"""
	if not foodDays:
		print('- **Food:** no food day written for it')
		return
	for entry, groups in foodDays:
		label, _, foodMade, foodBought, _, foodUsed, _, foodNet, rawMade, rawBought, _, rawUsed, _, rawNet, verdict, without, now = groups
		shown = (now if len(now) <= overview.exampleLength else now[:overview.exampleLength] + '...')
		withoutText = ((', meals gone without ' + without) if without is not None else '')
		print('- **Food, ' + label + ':** ' + verdict + ' - food made ' + foodMade + ', bought ' + foodBought + ', used ' + foodUsed + ', own net ' + foodNet + '; raw made ' + rawMade + ', bought ' + rawBought + ', used ' + rawUsed + ', own net ' + rawNet + withoutText + ' (line ' + str(entry.lineNumber) + '). As the next day began: ' + shown)


def writeDayGold(goldDays):
	"""
	Writes what each village's coins came in from and went out to on a game day, and the coins it held as the next day
	began

	@param goldDays The day's gold days - each the entry, the matched fields and the day's flows, or None
	"""
	for entry, groups, flows in goldDays:
		label, _, coinsIn, coinsOut, net, count = groups
		print('- **Gold, ' + label + ':** in ' + coinsIn + ', out ' + coinsOut + ', net ' + net + ' (line ' + str(entry.lineNumber) + '). As the next day began: ' + count + ((' - ' + flows) if flows else ''))


def writeDays(entries, workdays, foodDays, partialDay, goldDays, orderDays, watchDays, quests):
	"""
	Writes an overview of each game day as a whole - whether each village fed itself, each city's coins, work orders
	and watch, the quests picked, the workdays that started on it by profession, the deaths and newcomers, the
	warnings, how the game ran, what each village's resources did and what the totals grew by

	@param entries The entries
	@param workdays The workdays
	@param foodDays The food days by game day
	@param partialDay The run's first game day when it started partway through, or None
	@param goldDays The gold days by game day
	@param orderDays The order days by game day
	@param watchDays The watch days by game day
	@param quests The quests picked by game day
	"""
	print('## Days')
	print()
	bounds = dayBounds(entries)
	blocks = readTotalsBlocks(entries)
	villages = overview.readResources(entries)
	byDay = collections.defaultdict(list)
	for entry in entries:
		byDay[entry.day].append(entry)
	order = list(bounds)
	for day, (first, last) in bounds.items():
		onDay = byDay[day]
		dayWorkdays = [workday for workday in workdays if workday['day'] == day]
		dayFood = foodDays.get(day, [])
		dayGold = goldDays.get(day, [])
		dayOrders = orderDays.get(day, [])
		dayWatch = watchDays.get(day, [])
		deaths = [(entry, overview.deathPattern.match(entry.text)) for entry in onDay if overview.deathPattern.match(entry.text)]
		arrivals = [overview.arrivalPattern.match(entry.text).group(1) for entry in onDay if overview.arrivalPattern.match(entry.text)]
		warnings = collections.Counter(entry.kind for entry in onDay if entry.level in ('Warning', 'Error', 'Fatal'))
		exceptions = sum(1 for entry in onDay if entry.kind == 'Exception')
		snapshots = [overview.snapshotPattern.match(entry.text) for entry in onDay if overview.snapshotPattern.match(entry.text)]
		perf = [overview.perfAIPattern.match(entry.text) for entry in onDay if overview.perfAIPattern.match(entry.text)]
		hitches = sum(1 for entry in entries if overview.hitchPattern.match(entry.text) and overview.hitchTime(entry).day == day)
		professions = sorted(set(workday['profession'] for workday in dayWorkdays))
		idling = [(profession, idle(profession, [workday for workday in dayWorkdays if workday['profession'] == profession], partialDay)) for profession in professions]
		idling = dict((profession, reasons) for profession, reasons in idling if reasons)
		lagging = [(profession, behind(profession, [day], orderDays, watchDays)) for profession in professions]
		lagging = dict((profession, reasons) for profession, reasons in lagging if reasons)
		part = ''
		if day == partialDay:
			part = ', the run starting at ' + first
		if day == order[-1]:
			part += ', the run ending at ' + last
		print('### Day ' + str(day))
		print()
		short = ([part[len(', '):]] if part else [])
		for _, groups in dayFood:
			short.append(groups[0] + ' ' + groups[14])
		for _, groups, _ in dayGold:
			short.append(groups[0] + ' gold net ' + groups[4])
		for _, label, _, orders in dayOrders:
			short.append(label + ' ' + ordersDoneText(orders))
		for _, label, shifts in dayWatch:
			if shortShifts(shifts):
				short.append(label + ' watch short-handed: ' + ', '.join(shortShifts(shifts)))
		if dayWorkdays:
			short.append(workSummary(dayWorkdays))
		if idling:
			short.append('idle: ' + ', '.join(idling))
		if lagging:
			short.append('behind: ' + ', '.join(lagging))
		short.append(plural(len(deaths), 'death'))
		short.append(plural(sum(warnings.values()), 'warning'))
		fps = fpsAverage(snapshots)
		if fps is not None:
			short.append(fps + ' fps on average')
		print('In short: ' + '; '.join(short))
		print()
		print('- **Lines:** ' + str(len(onDay)) + ', from line ' + str(onDay[0].lineNumber) + ' (' + overview.realClock(onDay[0].elapsed) + ', ' + first + ') to line ' + str(onDay[-1].lineNumber) + ' (' + overview.realClock(onDay[-1].elapsed) + ', ' + last + ')' + part)
		writeDayFood(dayFood)
		writeDayGold(dayGold)
		writeDayOrders(dayOrders)
		writeDayWatch(dayWatch)
		writeDayQuests(quests.get(day, []))
		for label, nextWhen, own, falling, rising in resourceChanges(villages, day):
			print('- **Resources, ' + label + ':** ' + overview.signed(own) + ' on its own to the count on ' + nextWhen + ' - fell most: ' + (', '.join(name + ' ' + overview.signed(change) for name, change in falling) if falling else 'nothing') + '; rose most: ' + (', '.join(name + ' ' + overview.signed(change) for name, change in rising) if rising else 'nothing'))
		print('- **Deaths:** ' + (', '.join(match.group(1) + ' (' + (match.group(2) if match.group(2) is not None else 'no hit noted') + ', line ' + str(entry.lineNumber) + ')' for entry, match in deaths) if deaths else 'none'))
		print('- **Newcomers:** ' + ((str(len(arrivals)) + ' - ' + ', '.join(arrivals[:listListed]) + ((', ' + str(len(arrivals) - listListed) + ' more') if len(arrivals) > listListed else '')) if arrivals else 'none'))
		print('- **Warnings and errors:** ' + (str(sum(warnings.values())) + ' - ' + overview.counted(warnings, listListed + 2) if warnings else 'none') + ((', with ' + str(exceptions) + ' exceptions') if exceptions else ''))
		if snapshots:
			vikings = [int(match.group(7)) for match in snapshots]
			game = str(len(snapshots)) + ' snapshots, ' + ((fps + ' fps on average') if fps is not None else 'no frame rate') + ', slowest frame ' + str(max(int(match.group(2)) for match in snapshots)) + 'ms, ' + str(hitches) + ' hitches written, ' + str(min(vikings)) + ' to ' + str(max(vikings)) + ' vikings loaded'
			if perf:
				game += ', the vikings\' AI ' + amount(sum(float(match.group(1)) for match in perf) / len(perf)) + 'ms a frame on average and ' + amount(max(float(match.group(2)) for match in perf)) + 'ms at most'
				perSecond = [float(match.group(4)) for match in perf if match.group(4) is not None]
				if perSecond:
					game += ', ' + amount(sum(perSecond) / len(perSecond)) + 'ms a second'
			print('- **Game:** ' + game)
		print()
		if dayWorkdays:
			print('Workdays that started on the day:')
			print()
			print('profession | workdays | minutes at work | no work | made or brought in | idle | behind')
			print('--- | --- | --- | --- | --- | --- | ---')
			for profession in professions:
				found = [workday for workday in dayWorkdays if workday['profession'] == profession]
				work = sum(workday['work'] for workday in found)
				noWork = sum(workday['noWork'] for workday in found)
				share = ((str(round(100 * noWork / work)) + '%') if work > 0 else '-')
				idleReasons = idling.get(profession)
				behindReasons = lagging.get(profession)
				row = (profession, str(len(found)), amount(work / len(found)), share, madeText(sumParts(found)), ('; '.join(idleReasons) if idleReasons else '-'), ('; '.join(behindReasons) if behindReasons else '-'))
				print(' | '.join(cell(text) for text in row))
			print()
		growth = dayGrowth(blocks, day)
		if growth is not None:
			start, end, grown = growth
			print('What the totals grew by, from ' + (('the totals at ' + start.gameTime()) if start is not None else 'the run\'s start') + ' to those at ' + end.gameTime() + ':')
			print()
			shown = [category for category in dayTotals if category in grown]
			for category in shown:
				total, counts = grown[category]
				print('- **' + category + ':** ' + amount(total) + ((' - ' + listText(counts, listListed)) if counts else ''))
			if not shown:
				print('- nothing')
			print()


def main():
	"""
	Reads the run asked for and writes its daily summary
	"""
	parser = argparse.ArgumentParser(description='Writes a daily summary of a Viking Villages test run')
	parser.add_argument('log', nargs='?', default='', help='The run\'s file, or its name in the test log folder - the newest there when left out')
	parser.add_argument('--valheim', default=os.environ.get('ValheimPath', overview.defaultValheimPath), help='Valheim install folder')
	arguments = parser.parse_args()
	sys.stdout.reconfigure(encoding='utf-8')
	path = overview.findLog(arguments.log, arguments.valheim)
	header, entries, ended = overview.readRun(path)
	workdays = overview.readWorkdays(entries)
	foodDays = readFoodDays(entries)
	goldDays = readGoldDays(entries)
	orderDays = readOrderDays(entries)
	watchDays = readWatchDays(entries)
	quests = readQuests(entries, workdays)
	bounds = dayBounds(entries)
	firstDay = next(iter(bounds.items()), None)
	partialDay = (firstDay[0] if firstDay is not None and firstDay[1][0] != '00:00' else None)
	writeHeader(path, header, entries, ended, workdays, foodDays)
	writeGoals(entries)
	writeProfessions(workdays, partialDay, orderDays, watchDays, quests)
	writeDays(entries, workdays, foodDays, partialDay, goldDays, orderDays, watchDays, quests)


if __name__ == '__main__':
	main()
