"""
Draws a village's progress over a Viking Villages test run as an SVG, for the kri-vv-triage-testlog skill - a small chart
for each of its goals, its food and coins, and the resources that matter or moved the most, each over the run's game days

Usage:
	python -P .claude/skills/kri-vv-triage-testlog/scripts/progress.py [log] [--village <text>] > progress.svg

The log is found as overview.py finds it - a path, the name of a run's file in BepInEx\\VikingVillagesTestLog like
Swamp or Swamp-2.log, or with none given, the newest file there. The village is the one counted on the most game days,
or the first whose name or position holds the text given

The goals come from the run's Goals lines, or its vikings' snapshots when an older build wrote none, the food from its Food day lines, the coins in and out from its Gold day
lines and the rest from its Resources lines. A chart with nothing to show is left out
"""

import argparse
import collections
import html
import math
import os
import re
import sys

# The overview's parsing is shared, and -P leaves this script's folder off the path
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import overview

# Where a village stands, which every kind of line gives however it names the village
positionPattern = re.compile(r'\(-?\d+ -?\d+ -?\d+\)')

# When a count of resources was taken, like "day 41 06:00"
whenPattern = re.compile(r'^day (\d+) (\d\d):(\d\d)$')

# The meals and raw food a village has, like "Food: low - 1119 meals, 2.9 days for its ..., wanting 3.0 days, 775 raw"
foodNowPattern = re.compile(r'(\d+) meals, ([\d.]+) days for .*?wanting ([\d.]+) days, (\d+) raw')

# How many pieces of gear are at quality 1, in a Goals line's count by quality, like "q1 280, q2 18, q3 12"
qualityOnePattern = re.compile(r'\bq1 (\d+)')

# What a viking's snapshot gives of its kind, biome, village, worn gear and inventory slots, and before those, its
# profession when it's a city's
vikingPattern = re.compile(r'^Snapshot of .+? at \([^)]*\): (?:Profession: ([A-Za-z ]+?)(?: \(|, | \|).*?)?\b(PC|NPC) viking, ([A-Za-z ]+),.*?\| Village: (\([^)]*\)).*\| Gear: (.*?), \d+ ammo, \d+/(\d+) slots used')

# A worn piece that wears out, like "Lox Fur Jacket q1 100%"
wornPattern = re.compile(r'(?:^|, )([^,]+) q(\d+) \d+%')

# The worn pieces that aren't gear a viking upgrades - festive clothes and tools
notGearPattern = re.compile(r'Dress|Beads|Harvest|Straw Hat|Headscarf|\bCap\b|Crown|Plain \w+ Tunic|Cultivator|Hammer|\bHoe\b|Scythe|Torch|Pickaxe')

# The strength belt as a viking's gear names it
beltName = 'Megingjord'

# The slots a viking has with each size of pockets, the biomes a village can buy them in, and the city professions meant
# to have them (see CityQuests and ResourceBook in the mod)
pockets = (
	('wider pockets', 40, ('mountain', 'plains', 'mistlands', 'ashlands', 'deepnorth'), ('Adventurer', 'Hunter', 'Woodcutter', 'Forager', 'Jarl', 'Watch', 'Farm Guard')),
	('deeper pockets', 48, ('mistlands', 'ashlands', 'deepnorth'), ('Adventurer', 'Hunter', 'Woodcutter', 'Forager', 'Watch', 'Farm Guard'))
)

# How far apart two vikings' snapshots are, in seconds, when they're from different snapshots of the village
snapshotGap = 120

# The materials that get a chart whenever their count changed at all, and how many resources get one in all, the rest
# those that moved the most
coreResources = ('Stone', 'FineWood', 'RoundLog', 'YggdrasilWood', 'Resin', 'Coal', 'Flint', 'Copper', 'Tin', 'Bronze', 'Iron', 'Silver', 'BlackMetal', 'LeatherScraps', 'DeerHide', 'LoxPelt', 'LinenThread')
resourcesShown = 24

# The size of the drawing and its charts, in pixels
columns = 4
chartWidth = 280
chartHeight = 176
gapX = 24
gapY = 20
margin = 32
plotLeft = 40
plotRight = 12
plotTop = 48
plotBottom = 22

# The colors for light and dark, the first series' and then the second's
style = """
	svg { background: #ffffff; font-family: system-ui, "Segoe UI", sans-serif; }
	.ink { fill: #191919; }
	.muted { fill: #666666; }
	.grid { stroke: #e7e7e7; stroke-width: 1; }
	.line { fill: none; stroke-width: 2; stroke-linejoin: round; stroke-linecap: round; }
	.wanted { fill: none; stroke: #666666; stroke-width: 1.5; stroke-dasharray: 6 4; }
	.stroke0 { stroke: #257de0; }
	.stroke1 { stroke: #f47230; }
	.fill0 { fill: #257de0; }
	.fill1 { fill: #f47230; }
	.area { opacity: 0.1; }
	.end { stroke: #ffffff; stroke-width: 2; }
	.hit { fill: transparent; }
	.hit:hover { fill: #191919; fill-opacity: 0.08; }
	@media (prefers-color-scheme: dark)
	{
		svg { background: #191919; }
		.ink { fill: #efefef; }
		.muted { fill: #9c9c9c; }
		.grid { stroke: #303030; }
		.wanted { stroke: #9c9c9c; }
		.stroke0 { stroke: #338ced; }
		.stroke1 { stroke: #e76624; }
		.fill0 { fill: #338ced; }
		.fill1 { fill: #e76624; }
		.end { stroke: #191919; }
		.hit:hover { fill: #efefef; }
	}
"""


def placeOf(label):
	"""
	Finds where a village stands from how a line names it

	@param label The label, like "Hvitstad at (5238 1639 31)"
	@return Its position, like "(5238 1639 31)", or the label when it gives none
	"""
	match = positionPattern.search(label)
	return(match.group(0) if match is not None else label)


def dayTime(day, clock):
	"""
	Works out a point in time as a number of game days

	@param day The game day
	@param clock The time of day, like "06:00"
	@return Like 41.25
	"""
	hours, minutes = clock.split(':')
	return(int(day) + (int(hours) + int(minutes) / 60) / 24)


def dayText(time):
	"""
	Writes a point in time

	@param time The time in game days
	@return Like "day 41 06:00"
	"""
	minutes = round((time - math.floor(time)) * 1440)
	return('day ' + str(math.floor(time)) + ' %02d:%02d' % (minutes // 60, minutes % 60))


def numberText(number):
	"""
	Writes a count with its thousands apart

	@param number The number
	@return Like "57,397"
	"""
	return(format(round(number), ','))


def tickText(number):
	"""
	Writes a number beside an axis

	@param number The number
	@return Like "250", "1.5k" or "20k"
	"""
	return(((format(number / 1000, 'g') + 'k') if number >= 1000 else format(number, 'g')))


def niceStep(span, most):
	"""
	Finds a round step that splits a span into at most so many parts

	@param span The span, above 0
	@param most The most parts
	@return The step, 1, 2 or 5 times a power of ten and never below 1
	"""
	step = 1
	while True:
		for times in (1, 2, 5):
			if span / (step * times) <= most:
				return(step * times)
		step *= 10


class Chart:
	"""
	One small chart - its title, its one or two series, and how much of it is wanted
	"""

	def __init__(self, title, series, wanted=None, wantedName=''):
		"""
		Makes a chart

		@param title What it shows
		@param series Each series' name and its points in order, each a time in game days and a value
		@param wanted The points of how much is wanted, or None
		@param wantedName What that amount is, like "kept"
		"""
		self.title = title
		self.series = [(name, points) for name, points in series if points]
		self.wanted = (wanted or [])
		self.wantedName = wantedName

	def draw(self, left, top, firstTime, lastTime):
		"""
		Draws the chart

		@param left Its left edge
		@param top Its top edge
		@param firstTime The time its left end stands for, shared by every chart
		@param lastTime The time its right end stands for
		@return The SVG elements
		"""
		x0 = left + plotLeft
		x1 = left + chartWidth - plotRight
		y0 = top + chartHeight - plotBottom
		y1 = top + plotTop
		highest = max(value for points in [points for _, points in self.series] + [self.wanted] for _, value in points)
		step = niceStep(max(highest * 1.05, 1), 3)
		ceiling = step * math.ceil(max(highest * 1.05, 1) / step)
		toX = lambda time: round(x0 + (x1 - x0) * (time - firstTime) / max(lastTime - firstTime, 0.001), 1)
		toY = lambda value: round(y0 - (y0 - y1) * value / ceiling, 1)
		path = lambda points: ' '.join(('M' if index == 0 else 'L') + str(toX(time)) + ' ' + str(toY(value)) for index, (time, value) in enumerate(points))
		out = ['<g>']
		out.append(text(left, top + 14, self.title, 'ink', 13, 'start', 600))
		self.drawKey(out, left, top + 32)
		for index in range(round(ceiling / step) + 1):
			y = toY(index * step)
			out.append('<line class="grid" x1="' + str(x0) + '" y1="' + str(y) + '" x2="' + str(x1) + '" y2="' + str(y) + '"/>')
			out.append(text(x0 - 6, y + 4, tickText(index * step), 'muted', 10, 'end'))
		dayStep = niceStep(max(lastTime - firstTime, 1), 6)
		day = math.ceil(firstTime / dayStep) * dayStep
		while day <= lastTime:
			out.append(text(toX(day), y0 + 15, str(day), 'muted', 10, 'middle'))
			day += dayStep
		if self.wanted:
			out.append('<path class="wanted" d="' + path(self.wanted) + '"/>')
		for index, (_, points) in enumerate(self.series):
			if len(self.series) == 1 and len(points) > 1:
				out.append('<path class="area fill' + str(index) + '" d="' + path(points) + ' L' + str(toX(points[-1][0])) + ' ' + str(y0) + ' L' + str(toX(points[0][0])) + ' ' + str(y0) + ' Z"/>')
			out.append('<path class="line stroke' + str(index) + '" d="' + path(points) + '"/>')
		for index, (_, points) in enumerate(self.series):
			out.append('<circle class="end fill' + str(index) + '" cx="' + str(toX(points[-1][0])) + '" cy="' + str(toY(points[-1][1])) + '" r="5"/>')
		self.drawHits(out, toX, x0, x1, y0, y1)
		out.append('</g>')
		return(out)

	def drawKey(self, out, left, y):
		"""
		Draws the row under the title - each series' last value, with its color and name when there are two, and how much
		is wanted

		@param out The elements, added to
		@param left The row's left edge
		@param y The row's baseline
		"""
		x = left
		for index, (name, points) in enumerate(self.series):
			label = numberText(points[-1][1])
			if len(self.series) > 1:
				out.append('<line class="line stroke' + str(index) + '" x1="' + str(x + 1) + '" y1="' + str(y - 4) + '" x2="' + str(x + 13) + '" y2="' + str(y - 4) + '"/>')
				x += 19
				label = name + ' ' + label
			out.append(text(x, y, label, 'ink', 12))
			x += len(label) * 6.6 + 14
		if self.wanted:
			out.append('<line class="wanted" x1="' + str(x) + '" y1="' + str(y - 4) + '" x2="' + str(x + 16) + '" y2="' + str(y - 4) + '"/>')
			out.append(text(x + 21, y, self.wantedName + ' ' + numberText(self.wanted[-1][1]), 'muted', 12))

	def drawHits(self, out, toX, x0, x1, y0, y1):
		"""
		Draws the strips that show a point's numbers under the mouse, each reaching halfway to the points beside it

		@param out The elements, added to
		@param toX Works out where a time stands
		@param x0 The plot's left edge
		@param x1 The plot's right edge
		@param y0 The plot's bottom edge
		@param y1 The plot's top edge
		"""
		values = collections.defaultdict(list)
		for name, points in self.series:
			for time, value in points:
				values[time].append(((name + ' ') if len(self.series) > 1 else '') + numberText(value))
		for time, value in self.wanted:
			values[time].append(self.wantedName + ' ' + numberText(value))
		times = sorted(values)
		for index, time in enumerate(times):
			start = ((toX(times[index - 1]) + toX(time)) / 2 if index > 0 else x0)
			end = ((toX(times[index + 1]) + toX(time)) / 2 if index < len(times) - 1 else x1)
			out.append('<rect class="hit" x="' + str(round(start, 1)) + '" y="' + str(y1) + '" width="' + str(round(max(end - start, 1), 1)) + '" height="' + str(y0 - y1) + '"><title>' + html.escape(self.title + ', ' + dayText(time) + ': ' + ', '.join(values[time])) + '</title></rect>')


def text(x, y, content, kind, size, anchor='start', weight=400):
	"""
	Writes a piece of text

	@param x Where it stands
	@param y Its baseline
	@param content The text
	@param kind Its class, ink or muted
	@param size Its size in pixels
	@param anchor Which end of it stands at x
	@param weight Its weight
	@return The SVG element
	"""
	return('<text class="' + kind + '" x="' + str(round(x, 1)) + '" y="' + str(round(y, 1)) + '" font-size="' + str(size) + '" text-anchor="' + anchor + '" font-weight="' + str(weight) + '">' + html.escape(content) + '</text>')


def pickVillage(entries, wanted):
	"""
	Picks the village to draw - the one whose resources were counted the most times, the one with more when they tie, or
	the first whose name or position holds the text given

	@param entries The entries
	@param wanted The text, or ''
	@return Its position and the fullest name the run gives it
	"""
	names = collections.OrderedDict()
	for entry in entries:
		for pattern in (overview.resourcesPattern, overview.goalsPattern, overview.goldDayPattern):
			match = pattern.match(entry.text)
			if match is not None:
				place = placeOf(match.group(1))
				if place not in names or names[place].startswith('the village at '):
					names[place] = match.group(1)
	if wanted:
		for place, name in names.items():
			if wanted.lower() in name.lower():
				return(place, name)
		raise SystemExit('Found no village called ' + wanted + ' in the run - it has ' + (', '.join(names.values()) or 'none'))
	counts = {placeOf(label): (len(found), sum(found[-1][2].values())) for label, found in overview.readResources(entries).items()}
	if not counts:
		raise SystemExit('The run counted no village\'s resources, so there is nothing to draw')
	place = max(counts, key=counts.get)
	return(place, names[place])


def readFullest(entries, place):
	"""
	Reads a village's vikings from the snapshot of each game day that caught the most of them, since those away on
	quests aren't in it. In a city, only those with a profession are its own, as the travelers and traders staying in it
	have none

	@param entries The entries
	@param place The village's position
	@return Each day's snapshot in order, as its time in game days and its vikings, each the matched fields (see
		vikingPattern)
	"""
	snapshots = []
	last = None
	for entry in entries:
		match = (vikingPattern.match(entry.text) if entry.day is not None else None)
		if match is None or match.group(4) != place:
			continue
		if last is None or entry.elapsed - last > snapshotGap:
			snapshots.append((dayTime(entry.day, entry.clock), []))
		snapshots[-1][1].append(match.groups())
		last = entry.elapsed
	isCity = any(viking[0] is not None for _, vikings in snapshots for viking in vikings)
	fullest = collections.OrderedDict()
	for time, vikings in snapshots:
		vikings = [viking for viking in vikings if viking[0] is not None or not isCity]
		day = math.floor(time)
		if day not in fullest or len(vikings) > len(fullest[day][1]):
			fullest[day] = (time, vikings)
	return(list(fullest.values()))


def snapshotCharts(entries, place, stock):
	"""
	Makes the charts of a village's goals for a run with no Goals lines - the wood and circlets from its resources, and
	its gear, belts and pockets from its vikings' snapshots, each against how many of the vikings caught are meant to
	have it

	@param entries The entries
	@param place The village's position
	@param stock Each resource's points (see readStock)
	@return The charts
	"""
	upgraded, worn, belts, everyone, circletsWanted = ([] for _ in range(5))
	sewn = {name: ([], []) for name, _, _, _ in pockets}
	for time, vikings in readFullest(entries, place):
		pieces = [int(quality) for _, kind, _, _, gear, _ in vikings if kind == 'PC' for name, quality in wornPattern.findall(gear) if notGearPattern.search(name) is None]
		upgraded.append((time, sum(1 for quality in pieces if quality > 1)))
		worn.append((time, len(pieces)))
		belts.append((time, sum(1 for viking in vikings if beltName in viking[4])))
		everyone.append((time, len(vikings)))
		circletsWanted.append((time, sum(1 for profession, kind, _, _, _, _ in vikings if kind == 'PC' or profession == 'Jarl')))
		for name, slots, biomes, professions in pockets:
			if not any(biome.replace(' ', '').lower() in biomes for _, _, biome, _, _, _ in vikings):
				continue
			meant = [int(viking[5]) for viking in vikings if viking[0] is None or viking[0] in professions]
			sewn[name][0].append((time, sum(1 for has in meant if has >= slots)))
			sewn[name][1].append((time, len(meant)))
	return([
		Chart('Wood', [('', stock.get('Wood', []))]),
		Chart('PC Vikings\' worn gear upgraded at all', [('', upgraded)], worn, 'pieces worn'),
		Chart('Vikings wearing belts', [('', belts)], everyone, 'wanted'),
		Chart('Circlets held', [('', stock.get('HelmetDverger', []))], circletsWanted, 'wanted')
	] + [Chart('Vikings with ' + name, [('', has)], meant, 'wanted') for name, (has, meant) in sewn.items()])


def goalCharts(entries, place, stock):
	"""
	Makes the charts of a village's goals - its wood, its gear at full quality and what Haldor sells its vikings. A run
	with no Goals lines shows what its resources and snapshots tell (see snapshotCharts)

	@param entries The entries
	@param place The village's position
	@param stock Each resource's points (see readStock)
	@return The charts
	"""
	lines = [line for label, found in overview.readGoals(entries).items() if placeOf(label) == place for line in found]
	if not lines:
		return(snapshotCharts(entries, place, stock))
	charts = []
	for line in lines:
		# Quality 1 is a piece as it was made, so every other piece was upgraded
		pieces = line['shares'].get('gear at full quality', (0, 0))[1]
		made = qualityOnePattern.search(line['qualities'])
		line['shares']['upgraded gear'] = (pieces - (int(made.group(1)) if made is not None else 0), pieces)
	for name, title, wantedName in (('wood', 'Wood', 'chests keep'), ('upgraded gear', 'PC Vikings\' gear upgraded at all', 'pieces in all'), ('gear at full quality', 'PC Vikings\' gear at full quality', 'pieces in all')) + tuple((name, 'Vikings with ' + name, 'wanted') for name in overview.goalPurchases):
		points = [(dayTime(line['day'], line['clock']),) + line['shares'][name] for line in lines if name in line['shares']]
		charts.append(Chart(title, [('', [(time, has) for time, has, _ in points])], [(time, of) for time, _, of in points if of is not None], wantedName))
	charts.append(Chart('Coins to spend on Haldor\'s gear', [('', [(dayTime(line['day'], line['clock']), line['budget']) for line in lines])]))
	return(charts)


def supplyCharts(entries, place, stock):
	"""
	Makes the charts of a village's food and coins - what it has, and what came in and went out each game day

	@param entries The entries
	@param place The village's position
	@param stock Each resource's points (see readStock)
	@return The charts
	"""
	meals, mealsWanted, raw, made, used, rawMade, rawUsed, coinsIn, coinsOut = ([] for _ in range(9))
	for entry in entries:
		food = overview.foodDayPattern.match(entry.text)
		gold = overview.goldDayPattern.match(entry.text)
		if food is not None and placeOf(food.group(1)) == place:
			# The day's sums stand at its middle, and what's left at the moment it was counted
			middle = int(food.group(2)) + 0.5
			made.append((middle, int(food.group(3))))
			used.append((middle, int(food.group(6))))
			rawMade.append((middle, int(food.group(9))))
			rawUsed.append((middle, int(food.group(12))))
			now = foodNowPattern.search(food.group(17))
			if now is not None and entry.day is not None:
				time = dayTime(entry.day, entry.clock)
				count, lasts, wanted = int(now.group(1)), float(now.group(2)), float(now.group(3))
				meals.append((time, count))
				raw.append((time, int(now.group(4))))
				if lasts > 0:
					mealsWanted.append((time, count / lasts * wanted))
		if gold is not None and placeOf(gold.group(1)) == place:
			middle = int(gold.group(2)) + 0.5
			coinsIn.append((middle, int(gold.group(3))))
			coinsOut.append((middle, int(gold.group(4))))
	return([
		Chart('Meals', [('', meals)], mealsWanted, 'wanted, about'),
		Chart('Meals a day', [('made', made), ('used', used)]),
		Chart('Raw food', [('', raw)]),
		Chart('Raw food a day', [('made', rawMade), ('used', rawUsed)]),
		Chart('Coins', [('', stock.get('Coins', []))]),
		Chart('Coins a day', [('in', coinsIn), ('out', coinsOut)])
	])


def readStock(entries, place):
	"""
	Reads how many of each item a village held through the run

	@param entries The entries
	@param place The village's position
	@return Each item's points by its prefab name, each a time in game days and how many, 0 at a count without it
	"""
	counts = [count for label, found in overview.readResources(entries).items() if placeOf(label) == place for count in found]
	stock = {}
	for name in set(name for count in counts for name in count[2]):
		stock[name] = []
		for _, when, items, _, _ in counts:
			day, hours, minutes = whenPattern.match(when).groups()
			stock[name].append((dayTime(day, hours + ':' + minutes), items.get(name, 0)))
	return(stock)


def resourceCharts(stock):
	"""
	Makes the charts of a village's other resources - the core materials whose count changed, then those that moved the
	most over the run, in name order

	@param stock Each resource's points (see readStock)
	@return The charts, and how many more resources changed
	"""
	swings = {name: max(value for _, value in points) - min(value for _, value in points) for name, points in stock.items() if name not in ('Wood', 'Coins', 'BeltStrength', 'HelmetDverger')}
	changed = sorted((name for name, swing in swings.items() if swing > 0), key=lambda name: (name not in coreResources, -swings[name], name))
	return([Chart(name, [('', stock[name])]) for name in sorted(changed[:resourcesShown], key=str.lower)], max(len(changed) - resourcesShown, 0))


def draw(title, subtitle, sections):
	"""
	Draws the whole SVG

	@param title Its title
	@param subtitle The line under it
	@param sections Each section's heading, the note beside it or '', and its charts
	@return The SVG's text
	"""
	sections = [(heading, note, [chart for chart in charts if chart.series]) for heading, note, charts in sections]
	sections = [section for section in sections if section[2]]
	times = [time for _, _, charts in sections for chart in charts for _, points in chart.series for time, _ in points]
	width = margin * 2 + columns * chartWidth + (columns - 1) * gapX
	out = [text(margin, margin + 14, title, 'ink', 20, 'start', 600), text(margin, margin + 36, subtitle, 'muted', 12)]
	y = margin + 64
	for heading, note, charts in sections:
		out.append(text(margin, y + 14, heading, 'ink', 16, 'start', 600))
		if note:
			out.append(text(margin + len(heading) * 9 + 14, y + 14, note, 'muted', 12))
		y += 32
		for index, chart in enumerate(charts):
			out += chart.draw(margin + (index % columns) * (chartWidth + gapX), y + (index // columns) * (chartHeight + gapY), min(times), max(times))
		y += math.ceil(len(charts) / columns) * (chartHeight + gapY) + 16
	height = y + margin - 16
	return('\n'.join(['<svg xmlns="http://www.w3.org/2000/svg" width="' + str(width) + '" height="' + str(height) + '" viewBox="0 0 ' + str(width) + ' ' + str(height) + '" role="img" aria-label="' + html.escape(title) + '">', '<style>' + style + '</style>'] + out + ['</svg>']))


def main():
	"""
	Reads the run asked for and writes its village's progress as an SVG
	"""
	parser = argparse.ArgumentParser(description='Draws a village\'s progress over a Viking Villages test run as an SVG')
	parser.add_argument('log', nargs='?', default='', help='The run\'s file, or its name in the test log folder - the newest there when left out')
	parser.add_argument('--village', default='', help='Part of the name or position of the village to draw - the one counted the most when left out')
	parser.add_argument('--valheim', default=os.environ.get('ValheimPath', overview.defaultValheimPath), help='Valheim install folder')
	arguments = parser.parse_args()
	sys.stdout.reconfigure(encoding='utf-8')
	path = overview.findLog(arguments.log, arguments.valheim)
	_, entries, _ = overview.readRun(path)
	place, name = pickVillage(entries, arguments.village)
	stock = readStock(entries, place)
	hasGoals = any(placeOf(label) == place for label in overview.readGoals(entries))
	resources, left = resourceCharts(stock)
	days = [entry.day for entry in entries if entry.day is not None]
	print(draw(name + ' over ' + os.path.splitext(os.path.basename(path))[0], 'Game days ' + str(days[0]) + ' to ' + str(days[-1]) + '. The number under each title is the last one, and the numbers along the bottom are game days', [
		('Goals', ('' if hasGoals else 'This run wrote no Goals lines, so gear, belts and pockets are from the snapshot each day that caught the most Vikings'), goalCharts(entries, place, stock)),
		('Food and coins', '', supplyCharts(entries, place, stock)),
		('Resources', ('The main materials and those that moved the most' + ((' - ' + str(left) + ' more changed') if left > 0 else '')), resources)
	]))


if __name__ == '__main__':
	main()
