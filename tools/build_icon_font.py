"""Build game/assets/fonts/OathmereIcons.ttf and .fontcurves from the Ember forge mockup SVGs.

Python standard library only (fontTools and skia-pathops aren't installed), so this file
carries its own SVG path parser, stroker and TrueType writer.

Each icon is copied verbatim from the cited mockup (the build fails if the mockup no longer
contains it). Strokes become filled outlines as a union of same-direction pieces: one
round-capped "sausage" per path segment, so round joins fall out of the overlapping caps.
That is enough because FreeType fills nonzero and the engine's Slug shader saturates
abs(winding); overlaps of equal direction never cancel.

Usage:
  python tools/build_icon_font.py --packer <AssetPacker.exe> [--preview logs/icon-font]
"""
import argparse
import math
from pathlib import Path
import re
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parent.parent
MOCKUPS = ROOT / 'docs/ui/ember-forge/mockups'
FONTS = ROOT / 'game/assets/fonts'
CONSTANTS = ROOT / 'game/scripts/OathmereIcons.cs'
FAMILY = 'OathmereIcons'
UPM = 2048
FIRST_CODEPOINT = 0xE000

# (C# name, mockup, verbatim SVG markup, stroke width in viewBox units or None, fill)
# shortcut: one baked stroke width per icon (its dominant mockup use) and round joins
# everywhere; add a second glyph if a screen needs a visibly different weight.
ICONS = [
	('Close', 'RsPlay', '<path d="M6 6l12 12M18 6L6 18">', 3, False),
	('Backpack', 'RsRibbon', "'M6 8h12l1 12H5z M9 8V6a3 3 0 0 1 6 0v2 M9 13h6'", 2, False),
	('Skills', 'RsRibbon', "'M12 3l2.6 5.6 6 .7-4.5 4.1 1.2 6L12 16.5 6.7 19.4l1.2-6L3.4 9.3l6-.7z'", 2, False),
	('Gear', 'RsRibbon', "'M12 3l7 3v6c0 4.5-3 7.5-7 9-4-1.5-7-4.5-7-9V6z'", 2, False),
	('Journal', 'RsRibbon', "'M5 4h10a3 3 0 0 1 3 3v13H8a3 3 0 0 1-3-3z M5 17a3 3 0 0 1 3-3h10'", 2, False),
	('Party', 'RsRibbon', "'M6 8a3 3 0 1 0 6 0a3 3 0 1 0 -6 0 M3 19c0-3 2.7-5 6-5s6 2 6 5 M15 6.5a2.5 2.5 0 1 1 0 5 M17 14c2.5.5 4 2.2 4 5'", 2, False),
	('Menu', 'RsHud', "'M4 7h16 M4 12h16 M4 17h16'", 2, False),
	('Atlas', 'RsRibbon', "'M3 6l6-2 6 2 6-2v14l-6 2-6-2-6 2z M9 4v14 M15 6v14'", 2, False),
	('Settings', 'RsRibbon', "'M12 8.5a3.5 3.5 0 1 0 .1 0 M12 2v3 M12 19v3 M2 12h3 M19 12h3 M4.9 4.9l2.1 2.1 M17 17l2.1 2.1 M4.9 19.1L7 17 M17 7l2.1-2.1'", 2, False),
	('CloseAll', 'RsRibbon', '<path d="M8 3h13v13 M3 8h13v13H3z M7 12l5 5 M12 12l-5 5">', 2, False),
	('Hide', 'RsRibbon', '<path d="M3 12s3.5-6 9-6c2 0 3.7.8 5 1.8 M21 12s-3.5 6-9 6c-2 0-3.7-.8-5-1.8 M4 20L20 4">', 2.2, False),
	('Eye', 'RsJournal', '<path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12z M12 9.5a2.5 2.5 0 1 0 .1 0">', 2.2, False),
	('ChevronDown', 'RsChat', '<path d="M6 9l6 6 6-6">', 2.2, False),
	('ChevronLeft', 'RsAppearance', '<path d="M15 6l-6 6 6 6">', 2.4, False),
	('ArrowUp', 'RsShop', '<path d="M12 19V5 M5 12l7-7 7 7">', 2.6, False),
	('ArrowUpRight', 'RsParty', '<path d="M5 19L19 5 M15 5h4v4">', 2.6, False),
	('HeartFilled', 'RsMinimap', '<path d="M12 21s-8-5-8-11a4.5 4.5 0 0 1 8-2.8A4.5 4.5 0 0 1 20 10c0 6-8 11-8 11z">', None, True),
	('Heart', 'RsGear', "'M12 20s-7-4.4-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 10c0 5.6-7 10-7 10z'", 2.2, False),
	('Bolt', 'RsMinimap', '<path d="M13 3l-2 7h5l-6 11 2-8H7z">', 2.2, False),
	('BoltFilled', 'RsMinimap', '<path d="M13 3l-2 7h5l-6 11 2-8H7z">', 2.2, True),
	('StarFilled', 'RsSkills', '<path d="M12 2l2.9 6.5 7.1.7-5.4 4.7 1.6 7L12 17.3 5.8 20.9l1.6-7L2 9.2l7.1-.7z">', None, True),
	('Sort', 'RsInventory', '<path d="M7 4v16 M3 16l4 4 4-4 M14 6h7 M14 12h5 M14 18h3">', 2.4, False),
	('Eat', 'RsInventory', "'M6 3v8a3 3 0 0 0 6 0V3 M9 3v18 M17 3c-2 2-2 6 0 8v10'", 2.2, False),
	('Use', 'RsInventory', "'M4 20l8-8 M14 4l6 6-6 6-6-6z'", 2.2, False),
	('Drop', 'RsInventory', "'M12 4v12 M7 11l5 5 5-5 M5 20h14'", 2.2, False),
	('Examine', 'RsInventory', "'M11 4a7 7 0 1 0 0 14a7 7 0 1 0 0-14z M16 16l5 5'", 2.2, False),
	('Unequip', 'RsInventory', "'M12 20V8 M7 13l5-5 5 5 M5 4h14'", 2.2, False),
	('Weight', 'RsShop', '<path d="M6 8h12l2 12H4z M9 8a3 3 0 0 1 6 0">', 2.4, False),
	('ShieldCheck', 'RsShop', '<path d="M12 3l7 3v6c0 4.5-3 7.5-7 9-4-1.5-7-4.5-7-9V6z M9 12l2 2 4-4">', 2.2, False),
	('SlotHead', 'RsShop', "'M12 3a7 7 0 0 0-7 7v4h14v-4a7 7 0 0 0-7-7z M5 14v3 M19 14v3'", 2.2, False),
	('SlotBody', 'RsShop', "'M8 4l-4 3 2 4 2-1v10h8V10l2 1 2-4-4-3-2 2h-4z'", 2.2, False),
	('SlotLegs', 'RsShop', "'M7 3h10l-1 18h-3l-1-11-1 11H8z'", 2.2, False),
	('SlotFeet', 'RsShop', "'M7 4v11l-3 3v2h9v-4l7 2v2h0V4z'", 2.2, False),
	('Lock', 'RsLogin', '<path d="M7 11V8a5 5 0 0 1 10 0v3 M5 11h14v10H5z">', 2, False),
	('LockSmall', 'RsSkills', '<path d="M6 11h12v10H6z M9 11V8a3 3 0 0 1 6 0v3">', 3, False),
	('Sword', 'RsGear', "'M14.5 3H21v6.5L10 20.5 3.5 14z M6 12l6 6 M3 21l3-3'", 2.2, False),
	('CrossedSwords', 'RsGear', "'M4 4l16 16 M20 4L4 20 M4 4h4 M4 4v4 M20 4h-4 M20 4v4'", 2.2, False),
	('Slime', 'RsGear', "'M4 18c0-6 3.5-11 8-11s8 5 8 11z M9 13h.01 M15 13h.01'", 2, False),
	('Warden', 'RsGear', "'M5 20V11a7 7 0 0 1 14 0v9 M9 13h.01 M15 13h.01 M9 20v-3 M15 20v-3 M12 20v-3'", 2, False),
	('Skull', 'RsAtlas', "'M12 3c-4 0-7 3-7 7 0 2 1 4 3 5v3h8v-3c2-1 3-3 3-5 0-4-3-7-7-7z M9 11h.01 M15 11h.01'", 2.4, False),
	('SkullJaw', 'RsJournal', "'M12 3c-4 0-7 3-7 7 0 2 1 4 3 5v3h8v-3c2-1 3-3 3-5 0-4-3-7-7-7z M9 11h.01 M15 11h.01 M10 18v3 M14 18v3'", 2, False),
	('Grid', 'RsSkills', '<path d="M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z">', 2, False),
	('Smithing', 'RsSkills', '<path d="M3 10h13l3-3v6H8l-2 4h8 M6 17h12">', 2, False),
	('Combat', 'RsSkills', '<path d="M5 19L19 5 M15 5h4v4 M7 13l4 4 M5 17l2 2">', 2.2, False),
	('Recipe', 'RsJournal', '<path d="M6 4h9l3 3v13H6z M9 10h6 M9 14h6">', 2, False),
	('Pin', 'RsJournal', '<path d="M12 21s-6-6-6-11a6 6 0 0 1 12 0c0 5-6 11-6 11z M12 8.5a1.5 1.5 0 1 0 .1 0">', 2.2, False),
	('PinPlain', 'RsParty', '<path d="M12 21s-6-6-6-11a6 6 0 0 1 12 0c0 5-6 11-6 11z">', 2.4, False),
	('Farming', 'RsSkills', "'M12 21V11 M12 11c0-4-3-6-7-6 0 4 3 6 7 6z M12 13c0-3 3-5 7-5 0 3-3 5-7 5z'", 2, False),
	('Mining', 'RsSkills', "'M4 9c4-5 12-5 16 0 M12 6v15'", 2, False),
	('Fishing', 'RsSkills', "'M12 3v11a4 4 0 0 1-8 0 M12 3h3'", 2, False),
	('Hunting', 'RsSkills', "'M6 3c7 3 7 15 0 18 M6 3v18 M6 12h13 M16 9l3 3-3 3'", 2, False),
	('Cooking', 'RsSkills', "'M4 10h16v4a6 6 0 0 1-6 6h-4a6 6 0 0 1-6-6z M8 6c0-1 1-2 1-3 M12 6c0-1 1-2 1-3 M16 6c0-1 1-2 1-3'", 2, False),
	('Crafting', 'RsSkills', "'M5 19L17 7 M15 5a2 2 0 1 1 4 4 M5 19c3 1 6-2 9-1'", 2, False),
	('Alchemy', 'RsSkills', "'M9 3h6 M10 3v6L5 19a1 1 0 0 0 1 2h12a1 1 0 0 0 1-2l-5-10V3 M7 15h10'", 2, False),
	('Agility', 'RsSkills', "'M13 3.5a1.5 1.5 0 1 0 0.1 0 M7 21l3-6 3 2v4 M10 15l1-5 4 3 3-1 M11 10l-3 1-2 3'", 2, False),
	('Walk', 'RsAtlas', '<path d="M13 4a1.5 1.5 0 1 0 .1 0 M9 21l2-6 3 2v4 M11 15l1-6 3 3 3-1">', 2.4, False),
	('Hammer', 'RsCrafting', '<path d="M14 4l6 6-3 3-6-6z M11 7L4 20">', 2.2, False),
	('Flame', 'RsJournal', '<path d="M12 2c3 4 5 6 5 10a5 5 0 0 1-10 0c0-2 1-4 2-5 0 2 1 3 2 3 0-3 0-5 1-8z">', 2.2, False),
	('Check', 'RsJournal', '<path d="M4 12l5 5L20 6">', 2.4, False),
	('Quests', 'RsQuests', '<path d="M4 5a2 2 0 0 1 2-2h13v16H6a2 2 0 0 0-2 2z M4 21V5 M8 7h7 M8 11h5">', 1.9, False),
	('Crown', 'RsParty', '<path d="M3 8l4 4 5-7 5 7 4-4-2 11H5z">', 1.5, True),
	('More', 'RsParty', '<circle cx="5" cy="12" r="2"></circle><circle cx="12" cy="12" r="2"></circle><circle cx="19" cy="12" r="2"></circle>', None, True),
	('Plus', 'RsParty', '<path d="M12 5v14 M5 12h14">', 2.4, False),
	('Chat', 'RsParty', '<path d="M4 5h16v11H9l-5 4z">', 2.2, False),
	('Leave', 'RsParty', '<path d="M14 4h5v16h-5 M10 8l-4 4 4 4 M6 12h10">', 2.2, False),
	('Search', 'RsAtlas', '<path d="M10.5 4a6.5 6.5 0 1 0 .1 0 M15.5 15.5L20 20">', 2.4, False),
	('PlayerArrow', 'RsAtlas', '<path d="M12 2l7 19-7-4-7 4z"', None, True),
	('Locate', 'RsAtlas', '<path d="M12 8a4 4 0 1 0 .1 0 M12 2v3 M12 19v3 M2 12h3 M19 12h3">', 2.2, False),
	('Warning', 'RsAtlas', '<path d="M12 3l10 18H2z M12 10v4 M12 17v.5">', 2.4, False),
	('Village', 'RsAtlas', "'M3 21V10l9-6 9 6v11 M9 21v-6h6v6'", 2.4, False),
	('Stones', 'RsAtlas', "'M5 20V9l2-3 2 3v11 M15 20V8l2-3 2 3v12 M3 20h18'", 2.4, False),
	('Water', 'RsAtlas', "'M3 14c3-2 5 2 9 0s6 2 9 0 M3 19c3-2 5 2 9 0s6 2 9 0 M12 3c2 3 4 5 4 7a4 4 0 0 1-8 0c0-2 2-4 4-7z'", 2.4, False),
	('Grove', 'RsAtlas', "'M12 21V12 M12 3l6 9H6z M12 8l5 7H7z'", 2.4, False),
	('Person', 'RsAtlas', "'M12 8a3.5 3.5 0 1 0 .1 0 M5 21c0-4 3-6 7-6s7 2 7 6'", 2, False),
	('Board', 'RsAtlas', "'M4 4h16v12H4z M8 20l2-4 M16 20l-2-4 M8 9h8'", 2, False),
	('List', 'RsCrafting', '<path d="M4 6h16 M4 12h16 M4 18h10">', 2.4, False),
	('Furnace', 'RsCrafting', "'M5 21V9l7-6 7 6v12z M9 21v-5a3 3 0 0 1 6 0v5 M10 12c1 1 3 1 4 0'", 2, False),
	('Anvil', 'RsCrafting', "'M3 8h14l4-3v6H10l-2 4h8 M7 19h10 M10 15v4 M14 15v4'", 2, False),
	('Clock', 'RsCrafting', "'M12 7v5l3 2 M12 3a9 9 0 1 0 .1 0'", 2, False),
	('RotateLeft', 'RsAppearance', '<path d="M4 12a8 8 0 1 0 3-6.2 M4 4v5h5">', 2.2, False),
	('RotateRight', 'RsAppearance', '<path d="M20 12a8 8 0 1 1-3-6.2 M20 4v5h-5">', 2.2, False),
	('ZoomFace', 'RsAppearance', '<path d="M10.5 4a6.5 6.5 0 1 0 .1 0 M15.5 15.5L20 20 M10.5 8v5 M8 10.5h5">', 2.2, False),
	('Randomise', 'RsAppearance', '<path d="M4 4h16v16H4z M8.5 8.5h.01 M15.5 8.5h.01 M12 12h.01 M8.5 15.5h.01 M15.5 15.5h.01">', 2, False),
	('Play', 'RsMenu', '<path d="M7 4l13 8-13 8z">', None, True),
	('UiScale', 'RsMenu', '<path d="M4 9V4h5 M20 9V4h-5 M4 15v5h5 M20 15v5h-5">', 2.2, False),
	('Save', 'RsMenu', '<path d="M5 4h11l3 3v13H5z M8 4v5h7V4 M8 20v-6h8v6">', 2.2, False),
	('Interface', 'RsMenu', "'M3 5h18v14H3z M3 9h18 M8 9v10'", 2, False),
	('Graphics', 'RsMenu', "'M3 5h18v12H3z M8 21h8 M12 17v4'", 2, False),
	('Audio', 'RsMenu', "'M4 9h4l5-4v14l-5-4H4z M17 9a4 4 0 0 1 0 6 M19.5 6.5a8 8 0 0 1 0 11'", 2, False),
	('Controls', 'RsMenu', "'M6 9h12a4 4 0 0 1 0 8H6a4 4 0 0 1 0-8z M8 11v4 M6 13h4 M16 12h.01 M18 14h.01'", 2, False),
	('Minimap', 'RsMenu', "'M7 3h10l4 4v10l-4 4H7l-4-4V7z M12 10a2 2 0 1 0 .1 0'", 2, False),
	('Nameplate', 'RsMenu', "'M4 4h16v6H4z M12 14a3 3 0 1 0 .1 0 M7 22c0-3 2-5 5-5s5 2 5 5'", 2, False),
	('Receipt', 'RsMenu', "'M6 3h12v18l-3-2-3 2-3-2-3 2z M9 8h6 M9 12h6'", 2, False),
	('Keyboard', 'RsMenu', "'M3 7h18v10H3z M7 11h.01 M11 11h.01 M15 11h.01 M8 14h8'", 2, False),
	('Edit', 'RsLogin', '<path d="M5 21l2-6 9-9a2.1 2.1 0 0 1 3 3l-9 9z M14 7l3 3">', 2, False),
	('Info', 'RsLogin', '<circle cx="12" cy="12" r="9"></circle><path d="M12 11v6 M12 7.5v.01">', 2, False),
	('Alert', 'RsLogin', '<path d="M12 6v8 M12 18v.01">', 3, False),
	('Signal', 'RsLogin', '<svg width="18" height="14" viewBox="0 0 18 14" aria-hidden="true"><rect x="0" y="9" width="4" height="5" fill="#7fe3d4"></rect><rect x="7" y="5" width="4" height="9" fill="#7fe3d4"></rect><rect x="14" y="0" width="4" height="14" fill="#7fe3d4"></rect>', None, True),
	('Power', 'RsLogin', '<path d="M12 3v9 M6.3 7a8 8 0 1 0 11.4 0">', 2, False),
]

# ── SVG path parsing ─────────────────────────────────────────────────────────────

NUMBER = re.compile(r'[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?')
ARGS = {'M': 2, 'L': 2, 'H': 1, 'V': 1, 'C': 6, 'S': 4, 'Q': 4, 'T': 2, 'A': 7, 'Z': 0}


def tokens(d):
	for match in re.finditer(r'[MmLlHhVvCcSsQqTtAaZz]|' + NUMBER.pattern, d):
		yield match.group(0)


def parse_path(d):
	"""Subpaths as lists of segments: ('L', p0, p1), ('Q', p0, c, p1), ('C', p0, c1, c2, p1) or
	('A', centre, radius, angle0, sweep). Arcs keep their exact circle so offsets stay exact."""
	items = list(tokens(d))
	subpaths, current = [], None
	pen = start = (0.0, 0.0)
	last_cubic = last_quad = None
	i, command = 0, None
	while i < len(items):
		if items[i].isalpha():
			command = items[i]
			i += 1
			if command in 'Zz':
				if current is not None:
					if pen != start:
						current['segments'].append(('L', pen, start))
					current['closed'] = True
				pen = start
				last_cubic = last_quad = None
				current = None
				continue
		args = [float(v) for v in items[i:i + ARGS[command.upper()]]]
		i += ARGS[command.upper()]
		rel = command.islower()
		up = command.upper()

		def point(x, y):
			return (pen[0] + x, pen[1] + y) if rel else (x, y)

		if current is None and up != 'M':
			current = {'segments': [], 'closed': False}
			subpaths.append(current)
			start = pen
		if up == 'M':
			pen = start = point(*args)
			current = {'segments': [], 'closed': False}
			subpaths.append(current)
			command = 'l' if rel else 'L'  # extra pairs after a moveto are linetos
			last_cubic = last_quad = None
			continue
		segment = None
		if up == 'L':
			end = point(*args)
			segment = ('L', pen, end)
		elif up == 'H':
			end = (pen[0] + args[0], pen[1]) if rel else (args[0], pen[1])
			segment = ('L', pen, end)
		elif up == 'V':
			end = (pen[0], pen[1] + args[0]) if rel else (pen[0], args[0])
			segment = ('L', pen, end)
		elif up == 'C':
			c1, c2, end = point(*args[0:2]), point(*args[2:4]), point(*args[4:6])
			segment = ('C', pen, c1, c2, end)
		elif up == 'S':
			c1 = (2 * pen[0] - last_cubic[0], 2 * pen[1] - last_cubic[1]) if last_cubic else pen
			c2, end = point(*args[0:2]), point(*args[2:4])
			segment = ('C', pen, c1, c2, end)
		elif up == 'Q':
			c, end = point(*args[0:2]), point(*args[2:4])
			segment = ('Q', pen, c, end)
		elif up == 'T':
			c = (2 * pen[0] - last_quad[0], 2 * pen[1] - last_quad[1]) if last_quad else pen
			end = point(*args)
			segment = ('Q', pen, c, end)
		elif up == 'A':
			end = point(*args[5:7])
			segment = arc_segment(pen, args[0], args[1], args[2], args[3], args[4], end)
		last_cubic = segment[3] if segment[0] == 'C' else None
		last_quad = segment[2] if segment[0] == 'Q' else None
		current['segments'].append(segment)
		pen = end
	return [s for s in subpaths if s['segments']]


def arc_segment(p0, rx, ry, rotation, large, sweep, p1):
	# Every mockup arc is circular and unrotated; anything else needs the general form
	if abs(rx - ry) > 1e-6 or rotation != 0:
		raise ValueError(f'elliptical arc not supported: {rx} {ry} {rotation}')
	if p0 == p1:
		return ('L', p0, p1)
	r = abs(rx)
	mx, my = (p0[0] - p1[0]) / 2, (p0[1] - p1[1]) / 2
	half = math.hypot(mx, my)
	r = max(r, half)  # SVG scales an undersized radius up to fit
	h = math.sqrt(max(r * r - half * half, 0.0))
	nx, ny = my / half, -mx / half
	sign = -1 if large == sweep else 1
	centre = ((p0[0] + p1[0]) / 2 + sign * h * nx, (p0[1] + p1[1]) / 2 + sign * h * ny)
	a0 = math.atan2(p0[1] - centre[1], p0[0] - centre[0])
	a1 = math.atan2(p1[1] - centre[1], p1[0] - centre[0])
	delta = a1 - a0
	if sweep and delta < 0:
		delta += math.tau
	if not sweep and delta > 0:
		delta -= math.tau
	return ('A', centre, r, a0, delta)


# ── Segment geometry ─────────────────────────────────────────────────────────────

def seg_point(seg, t):
	kind = seg[0]
	if kind == 'L':
		(x0, y0), (x1, y1) = seg[1], seg[2]
		return (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t)
	if kind == 'Q':
		p0, c, p1 = seg[1:]
		u = 1 - t
		return (u * u * p0[0] + 2 * u * t * c[0] + t * t * p1[0], u * u * p0[1] + 2 * u * t * c[1] + t * t * p1[1])
	if kind == 'C':
		p0, c1, c2, p1 = seg[1:]
		u = 1 - t
		a, b, c, d = u * u * u, 3 * u * u * t, 3 * u * t * t, t * t * t
		return (a * p0[0] + b * c1[0] + c * c2[0] + d * p1[0], a * p0[1] + b * c1[1] + c * c2[1] + d * p1[1])
	centre, r, a0, delta = seg[1:]
	angle = a0 + delta * t
	return (centre[0] + r * math.cos(angle), centre[1] + r * math.sin(angle))


def seg_tangent(seg, t):
	# Numeric, nudged inward, so degenerate control points (c0 0 ...) still give a direction
	eps = 1e-4
	t0, t1 = max(0.0, t - eps), min(1.0, t + eps)
	for _ in range(6):
		a, b = seg_point(seg, t0), seg_point(seg, t1)
		dx, dy = b[0] - a[0], b[1] - a[1]
		length = math.hypot(dx, dy)
		if length > 1e-12:
			return (dx / length, dy / length)
		t0, t1 = max(0.0, t0 - 0.01), min(1.0, t1 + 0.01)
	return None


def seg_pieces(seg):
	if seg[0] == 'L':
		return 1
	if seg[0] == 'Q':
		return 4
	if seg[0] == 'C':
		return 8
	return max(2, math.ceil(abs(seg[4]) / (math.pi / 8)))


def seg_length(seg):
	n = 16
	pts = [seg_point(seg, i / n) for i in range(n + 1)]
	return sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts, pts[1:]))


def quad_through(a, b, ta, tb):
	"""Quadratic from a to b whose end tangents are ta and tb (tangent-line intersection)."""
	den = ta[0] * tb[1] - ta[1] * tb[0]
	mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
	if abs(den) < 1e-9:
		return mid
	dx, dy = b[0] - a[0], b[1] - a[1]
	s = (dx * tb[1] - dy * tb[0]) / den
	control = (a[0] + ta[0] * s, a[1] + ta[1] * s)
	chord = math.hypot(dx, dy)
	if math.hypot(control[0] - mid[0], control[1] - mid[1]) > chord * 2:
		return mid
	return control


def arc_quads(centre, r, a0, sweep):
	"""Circular arc as quadratics of at most 45 degrees (0.3% radial error)."""
	n = max(1, math.ceil(abs(sweep) / (math.pi / 4) - 1e-9))
	step = sweep / n
	out = []
	for i in range(n):
		s0, s1 = a0 + step * i, a0 + step * (i + 1)
		p0 = (centre[0] + r * math.cos(s0), centre[1] + r * math.sin(s0))
		p1 = (centre[0] + r * math.cos(s1), centre[1] + r * math.sin(s1))
		k = r / math.cos(step / 2)
		mid = (s0 + s1) / 2
		out.append(('Q', p0, (centre[0] + k * math.cos(mid), centre[1] + k * math.sin(mid)), p1))
	return out


def disc(centre, r):
	return arc_quads(centre, r, 0.0, math.tau)


def offset_side(seg, hw, side):
	"""One side of a segment's stroke as quadratics, side=+1 left of travel, -1 right."""
	n = seg_pieces(seg)
	out = []
	for i in range(n):
		t0, t1 = i / n, (i + 1) / n
		d0, d1 = seg_tangent(seg, t0), seg_tangent(seg, t1)
		p0, p1 = seg_point(seg, t0), seg_point(seg, t1)
		a = (p0[0] - d0[1] * hw * side, p0[1] + d0[0] * hw * side)
		b = (p1[0] - d1[1] * hw * side, p1[1] + d1[0] * hw * side)
		if seg[0] == 'L':
			out.append(('L', a, b))
		else:
			out.append(('Q', a, quad_through(a, b, d0, d1), b))
	return out


def reverse(contour):
	return [('L', s[2], s[1]) if s[0] == 'L' else ('Q', s[3], s[2], s[1]) for s in reversed(contour)]


def sausage(seg, hw):
	"""A segment's stroke with round caps, as one closed contour."""
	if seg_length(seg) < 1e-3:
		return disc(seg_point(seg, 0), hw)
	start_dir, end_dir = seg_tangent(seg, 0.0), seg_tangent(seg, 1.0)
	left = offset_side(seg, hw, +1)
	right = reverse(offset_side(seg, hw, -1))
	end_angle = math.atan2(end_dir[1], end_dir[0])
	start_angle = math.atan2(start_dir[1], start_dir[0])
	# offset_side(+1) sits at angle a + 90 degrees from the travel direction a; each cap
	# swings half a turn from one side to the other around the outside of its end
	end_cap = arc_quads(seg_point(seg, 1.0), hw, end_angle + math.pi / 2, -math.pi)
	start_cap = arc_quads(seg_point(seg, 0.0), hw, start_angle - math.pi / 2, -math.pi)
	return left + end_cap + right + start_cap


def fill_contour(subpath):
	out = []
	for seg in subpath['segments']:
		if seg[0] == 'L':
			out.append(seg)
		elif seg[0] == 'Q':
			out.append(seg)
		elif seg[0] == 'C':
			n = 8
			for i in range(n):
				t0, t1 = i / n, (i + 1) / n
				a, b = seg_point(seg, t0), seg_point(seg, t1)
				out.append(('Q', a, quad_through(a, b, seg_tangent(seg, t0), seg_tangent(seg, t1)), b))
		else:
			out.extend(arc_quads(*seg[1:]))
	first, last = out[0][1], out[-1][-1]
	if math.hypot(first[0] - last[0], first[1] - last[1]) > 1e-9:
		out.append(('L', last, first))
	return out


def signed_area(contour):
	area = 0.0
	for seg in contour:
		pts = [seg[1], seg[2]] if seg[0] == 'L' else [seg[1], seg_point(seg, 0.5), seg[3]]
		for a, b in zip(pts, pts[1:]):
			area += a[0] * b[1] - b[0] * a[1]
	return area / 2


# ── SVG markup to contours ───────────────────────────────────────────────────────

def attr(markup, name):
	match = re.search(r'\b' + name + r'="([^"]*)"', markup)
	return match.group(1) if match else None


def elements(markup):
	"""(path data, viewBox) for an icon citation: a bare quoted d string or SVG markup."""
	if markup.startswith("'"):
		return [markup.strip("'")], (0, 0, 24, 24)
	vb = attr(markup, 'viewBox')
	box = tuple(float(v) for v in vb.split()) if vb else (0, 0, 24, 24)
	datas = []
	for tag in re.finditer(r'<(path|circle|rect)\b[^>]*>?', markup):
		element = tag.group(0)
		if tag.group(1) == 'path':
			datas.append(attr(element, 'd'))
		elif tag.group(1) == 'circle':
			cx, cy, r = (float(attr(element, k)) for k in ('cx', 'cy', 'r'))
			datas.append(f'M{cx + r} {cy}A{r} {r} 0 1 0 {cx - r} {cy}A{r} {r} 0 1 0 {cx + r} {cy}z')
		else:
			x, y, w, h = (float(attr(element, k)) for k in ('x', 'y', 'width', 'height'))
			datas.append(f'M{x} {y}h{w}v{h}h{-w}z')
	return datas, box


def icon_contours(markup, stroke, fill):
	datas, box = elements(markup)
	contours = []
	for d in datas:
		for subpath in parse_path(d):
			if fill:
				contours.append(fill_contour(subpath))
			if stroke:
				contours.extend(sausage(seg, stroke / 2) for seg in subpath['segments'])
	# Same direction for every contour, so overlapping pieces union instead of cancelling
	contours = [c if signed_area(c) > 0 else reverse(c) for c in contours]
	return contours, box


# ── TrueType writer ──────────────────────────────────────────────────────────────

def to_font(contours, box):
	vx, vy, vw, vh = box
	scale = UPM / max(vw, vh)
	ox, oy = (UPM - vw * scale) / 2, (UPM - vh * scale) / 2

	def map_point(p):
		# SVG is y-down; the font is y-up with the em box sitting on the baseline
		return (round((p[0] - vx) * scale + ox), round(UPM - ((p[1] - vy) * scale + oy)))

	glyph = []
	for contour in contours:
		points = []
		for seg in contour:
			points.append((map_point(seg[1]), True))
			if seg[0] == 'Q':
				points.append((map_point(seg[2]), False))
		# Drop repeated on-curve points left by rounding
		cleaned = []
		for p in points:
			if cleaned and cleaned[-1] == p and p[1]:
				continue
			cleaned.append(p)
		if len(cleaned) >= 3:
			glyph.append(cleaned)
	return glyph


def glyf_data(glyph):
	if not glyph:
		return b'', (0, 0, 0, 0), 0, 0
	xs = [p[0][0] for c in glyph for p in c]
	ys = [p[0][1] for c in glyph for p in c]
	bbox = (min(xs), min(ys), max(xs), max(ys))
	ends, count = [], 0
	for contour in glyph:
		count += len(contour)
		ends.append(count - 1)
	flags = bytes(1 if on else 0 for c in glyph for (_, on) in c)
	dx, dy, px, py = [], [], 0, 0
	for contour in glyph:
		for (x, y), _ in contour:
			dx.append(x - px)
			dy.append(y - py)
			px, py = x, y
	data = struct.pack('>hhhhh', len(glyph), *bbox)
	data += struct.pack(f'>{len(ends)}H', *ends) + struct.pack('>H', 0) + flags
	data += struct.pack(f'>{len(dx)}h', *dx) + struct.pack(f'>{len(dy)}h', *dy)
	data += b'\0' * (-len(data) % 4)
	return data, bbox, count, len(glyph)


def checksum(data):
	data += b'\0' * (-len(data) % 4)
	return sum(struct.unpack(f'>{len(data) // 4}I', data)) & 0xFFFFFFFF


def cmap_table(mapping):
	# Format 4 over contiguous runs; mapping is codepoint -> glyph id, both ascending
	runs = []
	for cp, gid in sorted(mapping.items()):
		if runs and cp == runs[-1][1] + 1 and gid - cp == runs[-1][2]:
			runs[-1][1] = cp
		else:
			runs.append([cp, cp, gid - cp])
	runs.append([0xFFFF, 0xFFFF, 1])
	segx2 = len(runs) * 2
	search = 2 ** int(math.log2(len(runs))) * 2
	sub = struct.pack('>HHHHHHH', 4, 0, 0, segx2, search, int(math.log2(search // 2)), segx2 - search)
	sub += b''.join(struct.pack('>H', r[1]) for r in runs) + struct.pack('>H', 0)
	sub += b''.join(struct.pack('>H', r[0]) for r in runs)
	sub += b''.join(struct.pack('>H', r[2] & 0xFFFF) for r in runs)
	sub += b''.join(struct.pack('>H', 0) for _ in runs)
	sub = sub[:2] + struct.pack('>H', len(sub)) + sub[4:]
	return struct.pack('>HHHHI', 0, 1, 3, 1, 12) + sub


def name_table():
	names = {
		0: 'Oathmere mockup art, Ember forge UI icons',
		1: FAMILY, 2: 'Regular', 3: f'{FAMILY}-Regular-1.0', 4: FAMILY, 5: 'Version 1.0', 6: f'{FAMILY}-Regular',
	}
	records, strings = b'', b''
	for name_id, text in names.items():
		raw = text.encode('utf-16-be')
		records += struct.pack('>HHHHHH', 3, 1, 0x409, name_id, len(raw), len(strings))
		strings += raw
	return struct.pack('>HHH', 0, len(names), 6 + len(records)) + records + strings


def build_ttf(glyphs, mapping):
	"""glyphs: list of point-contour lists, index = glyph id (0 .notdef, 1 space)."""
	glyf, loca = b'', [0]
	metrics, max_points, max_contours = [], 0, 0
	xmin = ymin = 32767
	xmax = ymax = -32768
	for glyph in glyphs:
		data, bbox, points, contours = glyf_data(glyph)
		glyf += data
		loca.append(len(glyf))
		metrics.append((UPM, bbox[0]))
		max_points, max_contours = max(max_points, points), max(max_contours, contours)
		if data:
			xmin, ymin = min(xmin, bbox[0]), min(ymin, bbox[1])
			xmax, ymax = max(xmax, bbox[2]), max(ymax, bbox[3])
	count = len(glyphs)
	tables = {
		# created/modified are fixed at 0 so a rebuild is byte-identical
		'head': struct.pack('>IIIIHHqqhhhhHHhhh', 0x00010000, 0x00010000, 0, 0x5F0F3CF5, 0x000B, UPM, 0, 0,
			xmin, ymin, xmax, ymax, 0, 8, 2, 1, 0),
		'hhea': struct.pack('>IhhhHhhhhhhhhhhhH', 0x00010000, UPM, 0, 0, UPM, min(m[1] for m in metrics),
			min(UPM - xmax, 0), xmax, 1, 0, 0, 0, 0, 0, 0, 0, count),
		'maxp': struct.pack('>IHHHHHHHHHHHHHH', 0x00010000, count, max_points, max_contours, 0, 0, 2, 0, 0, 0, 0, 0,
			0, 0, 0),
		# Version 4, 96 bytes; unicode range bit 60 is the Private Use Area
		'OS/2': struct.pack('>HhHHH10h h10sIIII4sHHHhhhHHIIhhHHH', 4, UPM, 400, 5, 0,
			UPM // 2, UPM // 2, 0, 0, UPM // 2, UPM // 2, 0, UPM // 2, UPM // 20, UPM // 4, 0,
			b'\0' * 10, 1, 1 << 28, 0, 0, b'OATH', 0x40, min(mapping), max(mapping),
			UPM, 0, 0, UPM, 0, 1, 0, UPM // 2, UPM, 0, 0x20, 0),
		'hmtx': b''.join(struct.pack('>Hh', a, l) for a, l in metrics),
		'cmap': cmap_table(mapping),
		'loca': struct.pack(f'>{len(loca)}I', *loca),
		'glyf': glyf,
		'name': name_table(),
		'post': struct.pack('>IIhhIIIII', 0x00030000, 0, -UPM // 10, UPM // 20, 0, 0, 0, 0, 0),
	}
	tags = sorted(tables)
	search = 2 ** int(math.log2(len(tags)))
	header = struct.pack('>IHHHH', 0x00010000, len(tags), search * 16, int(math.log2(search)), len(tags) * 16 - search * 16)
	offset = 12 + 16 * len(tags)
	directory, body = b'', b''
	for tag in tags:
		data = tables[tag]
		directory += struct.pack('>4sIII', tag.encode(), checksum(data), offset + len(body), len(data))
		body += data + b'\0' * (-len(data) % 4)
	font = bytearray(header + directory + body)
	head_offset = 12 + 16 * len(tags) + sum(len(tables[t]) + (-len(tables[t]) % 4) for t in tags[:tags.index('head')])
	struct.pack_into('>I', font, head_offset + 8, (0xB1B0AFBA - checksum(bytes(font))) & 0xFFFFFFFF)
	return bytes(font)


# ── Build ────────────────────────────────────────────────────────────────────────

def check_sources():
	cs = CONSTANTS.read_text(encoding='utf-8')
	declared = re.findall(r'public const string (\w+) = "\\U0000([0-9A-F]{4})";', cs)
	expected = [(name, f'{FIRST_CODEPOINT + i:04X}') for i, (name, *_) in enumerate(ICONS)]
	if declared != expected:
		sys.exit(f'{CONSTANTS.name} has drifted from ICONS: expected {expected[:3]}..., found {declared[:3]}...')
	for name, mockup, markup, _, _ in ICONS:
		if markup not in (MOCKUPS / f'{mockup}.dc.html').read_text(encoding='utf-8'):
			sys.exit(f'{name}: {mockup}.dc.html no longer contains {markup}')


def preview(ttf_path, out_dir):
	"""Side-by-side check: resvg renders each cited SVG, FreeType (Pillow) renders the glyph."""
	from PIL import Image, ImageChops, ImageFont, ImageDraw
	import io
	import resvg_py
	size, columns = 96, 10
	out_dir.mkdir(parents=True, exist_ok=True)
	font = ImageFont.truetype(str(ttf_path), size)
	rows = math.ceil(len(ICONS) / columns)
	sheet = Image.new('L', (columns * size * 2, rows * size), 0)
	report = []
	for i, (name, _, markup, stroke, fill) in enumerate(ICONS):
		datas, box = elements(markup)
		body = ''.join(f'<path d="{d}"/>' for d in datas)
		paint = (f'fill="{"white" if fill else "none"}" stroke="{"white" if stroke else "none"}" '
			f'stroke-width="{stroke or 0}" stroke-linecap="round" stroke-linejoin="round"')
		vx, vy, vw, vh = box
		side = max(vw, vh)
		svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" '
			f'viewBox="{vx - (side - vw) / 2} {vy - (side - vh) / 2} {side} {side}"><g {paint}>{body}</g></svg>')
		reference = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=size, height=size)))).getchannel('A')
		glyph = Image.new('L', (size, size), 0)
		ImageDraw.Draw(glyph).text((0, 0), chr(FIRST_CODEPOINT + i), font=font, fill=255, anchor='la')
		diff = ImageChops.difference(reference, glyph)
		bad = sum(1 for v in diff.tobytes() if v > 128)
		report.append((bad, name))
		x, y = (i % columns) * size * 2, (i // columns) * size
		sheet.paste(reference, (x, y))
		sheet.paste(glyph, (x + size, y))
	sheet.save(out_dir / 'icons-svg-vs-ttf.png')
	report.sort(reverse=True)
	(out_dir / 'diff.txt').write_text('\n'.join(f'{bad:5d} {name}' for bad, name in report) + '\n', encoding='utf-8')
	return report


def check_baked(path):
	"""Every icon codepoint must bake to a glyph with an outline (layout: engine FontAsset.hpp)."""
	import struct
	data = path.read_bytes()
	magic, version, count = struct.unpack_from('<4sII', data)
	assert magic == b'AFCV' and version == 1, (magic, version)
	outlined = set()
	for i in range(count):
		record = struct.unpack_from('<I7fIHH', data, 36 + 40 * i)
		if record[9] > 0:  # bandCountX; zero bands draw nothing
			outlined.add(record[0])
	missing = [name for i, (name, *_) in enumerate(ICONS) if FIRST_CODEPOINT + i not in outlined]
	assert not missing, f'icons baked without an outline: {missing}'
	print(f'{path}: {len(ICONS)} icon glyphs baked with outlines')


def main():
	parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
	parser.add_argument('--packer', type=Path, required=True, help='AssetPacker executable used for bake-font')
	parser.add_argument('--preview', type=Path, help='write an SVG-vs-glyph comparison sheet here (needs Pillow, resvg_py)')
	args = parser.parse_args()
	check_sources()

	glyphs, mapping = [[], []], {0x20: 1}
	for i, (name, _, markup, stroke, fill) in enumerate(ICONS):
		contours, box = icon_contours(markup, stroke, fill)
		glyphs.append(to_font(contours, box))
		mapping[FIRST_CODEPOINT + i] = len(glyphs) - 1
	ttf_path = FONTS / f'{FAMILY}.ttf'
	ttf_path.write_bytes(build_ttf(glyphs, mapping))
	print(f'{ttf_path}: {len(ICONS)} icons, U+{FIRST_CODEPOINT:04X}..U+{FIRST_CODEPOINT + len(ICONS) - 1:04X}')
	subprocess.run([str(args.packer), 'bake-font', str(ttf_path), str(FONTS)], check=True)
	check_baked(FONTS / f'{FAMILY}.fontcurves')

	if args.preview:
		report = preview(ttf_path, args.preview)
		print('worst pixel mismatches:', ', '.join(f'{name} {bad}' for bad, name in report[:5]))


if __name__ == '__main__':
	main()
